#!/usr/bin/env python3
"""Run the same Unity project workflows on Windows and Linux (Python 3.11+)."""
from __future__ import annotations

import argparse
import hashlib
import json
import os
from pathlib import Path
import platform
import shlex
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
COMMANDS = ('open', 'play', 'ui-design', 'prepare-ui', 'doctor', 'check', 'check-android', 'test', 'playtest', 'smoke', 'build',
            'build-windows', 'build-linux', 'prepare', 'v04', 'probe', 'simulate',
            'review', 'benchmark', 'install', 'validate', 'validate-v04',
            'validate-v03', 'validate-immersive')


def find_editor(root=ROOT, system=None, environ=None):
    env = os.environ if environ is None else environ
    system = system or platform.system()
    version = next(line.split(':', 1)[1].strip() for line in
                   (root / 'ProjectSettings/ProjectVersion.txt').read_text().splitlines()
                   if line.startswith('m_EditorVersion:'))
    if env.get('UNITY_EDITOR'):
        editor = Path(env['UNITY_EDITOR']).expanduser()
        if not editor.is_file():
            raise FileNotFoundError(f'UNITY_EDITOR does not point to an executable: {editor}')
        return editor
    if system == 'Windows':
        candidates = [Path(env.get('ProgramFiles', r'C:\Program Files')) /
                      'Unity/Hub/Editor' / version / 'Editor/Unity.exe']
        if env.get('APPDATA'):
            path = Path(env['APPDATA']) / 'UnityHub/secondaryInstallPath.json'
            if path.is_file():
                try:
                    install = json.loads(path.read_text(encoding='utf-8-sig'))
                    if isinstance(install, str) and install:
                        candidates.append(Path(install) / version / 'Editor/Unity.exe')
                except (ValueError, OSError):
                    pass
    elif system == 'Darwin':
        candidates = [Path('/Applications/Unity/Hub/Editor') / version /
                      'Unity.app/Contents/MacOS/Unity']
    else:
        candidates = [Path.home() / 'Unity/Hub/Editor' / version / 'Editor/Unity',
                      Path('/opt/unityhub/editor') / version / 'Editor/Unity']
    for candidate in candidates:
        if candidate.is_file():
            return candidate
    raise FileNotFoundError(f'Install Unity {version} with Unity Hub, or set UNITY_EDITOR '
                            'to the full path of Unity.exe (Windows) / Unity (Linux).')


def unity6_project(root, *, dry_run=False):
    """Use one editable Assets tree and distinct package graphs, settings and import caches."""
    project = root / 'Library/Unity6'
    if dry_run:
        return project
    profile = root / 'Tools/Unity6'
    if (project / 'Temp/UnityLockfile').exists():
        raise ValueError(f'Unity 6 already has this project open: {project}')
    project.mkdir(parents=True, exist_ok=True)
    for name in ('Assets', 'Builds'):
        source, target = root / name, project / name
        source.mkdir(exist_ok=True)
        if target.exists():
            if not target.samefile(source):
                raise ValueError(f'Expected {target} to link to {source}')
        elif os.name == 'nt':
            subprocess.run(['cmd', '/d', '/c', 'mklink', '/J', str(target), str(source)], check=True)
        else:
            target.symlink_to(source, target_is_directory=True)
    # Copy common settings first. Unity 6 has its own serialized PlayerSettings and UPM lock.
    for folder in ('ProjectSettings', 'Packages'):
        dest = project / folder
        dest.mkdir(exist_ok=True)
        sources = {f.name: f for f in (root / folder).iterdir() if f.is_file()}
        sources.update({f.name: f for f in (profile / folder).iterdir() if f.is_file()})
        for name, source in sources.items():
            target = dest / name
            if not target.exists() or target.read_bytes() != source.read_bytes():
                shutil.copyfile(source, target)
    return project


def unity_command(command, root, editor, system, headless=False):
    logs = root / 'Builds/Logs'
    target = 'Win64' if system == 'Windows' else 'OSXUniversal' if system == 'Darwin' else 'Linux64'
    target = {'build': 'Android', 'check-android': 'Android', 'probe': 'Android', 'build-windows': 'Win64',
              'build-linux': 'Linux64'}.get(command, target)
    args = [str(editor), '-projectPath', str(root), '-buildTarget', target,
            '-logFile', str(logs / (command + '.log'))]
    interactive = command in ('open', 'play', 'ui-design')
    tests = command in ('test', 'playtest', 'smoke')
    if not interactive:
        args += ['-batchmode']
    # PlayMode tests and smoke checks must render the real UI and characters.
    if not interactive and (headless or command not in ('playtest', 'smoke', 'review')):
        args += ['-nographics']
    elif system == 'Linux':
        args += ['-force-glcore']
    if tests:
        mode = 'EditMode' if command == 'test' else 'PlayMode'
        test_filter = 'EscapeWay.Tests.DesktopSmokeTests' if command == 'smoke' else 'EscapeWay.Tests'
        args += ['-runTests', '-testPlatform', mode, '-testFilter', test_filter,
                 '-testResults', str(root / 'Builds' / (command + '-results.xml'))]
    else:
        if not interactive:
            args += ['-quit']
        methods = {'open': 'EditorLaunch.Open', 'play': 'EditorLaunch.Play',
                   'ui-design': 'UIDesignWindow.Open', 'prepare-ui': 'UIDesignWorkspace.Prepare',
                   'check': 'EditorLaunch.ValidateProject', 'check-android': 'EditorLaunch.ValidateAndroid',
                   'build': 'ProjectBuilder.BuildAndroid',
                   'build-windows': 'DesktopBuilder.BuildWindows64',
                   'build-linux': 'DesktopBuilder.BuildLinux64', 'prepare': 'V04Builder.Generate',
                   'v04': 'V04Builder.Generate', 'probe': 'AndroidProbe.Build',
                   'simulate': 'BalanceSimulation.Run', 'review': 'ArtReviewBuilder.Run'}
        args += ['-executeMethod', 'EscapeWay.Editor.' + methods[command]]
    return args


def editor_data(editor):
    return editor.parents[1] if sys.platform == 'darwin' else editor.parent / 'Data'


def benchmark(editor, arguments, env):
    data = editor_data(editor)
    mono = data / ('MonoBleedingEdge/bin/mono.exe' if os.name == 'nt' else 'MonoBleedingEdge/bin/mono')
    compiler = data / 'MonoBleedingEdge/lib/mono/4.5/csc.exe'
    sources = sorted((ROOT / 'Assets/EscapeWay/Scripts/Domain').glob('*.cs')) + [ROOT / 'Tools/BotBenchmark.cs']
    fingerprint = hashlib.sha256(b''.join(p.read_bytes() for p in sources)).hexdigest()[:16]
    binary = ROOT / 'Builds/Tools' / ('BotBenchmark-' + fingerprint + '.exe')
    binary.parent.mkdir(parents=True, exist_ok=True)
    if not mono.is_file() or not compiler.is_file():
        raise FileNotFoundError('The Unity installation must include MonoBleedingEdge (Mono and csc).')
    if not binary.exists():
        subprocess.run([str(mono), str(compiler), '-nologo', '-langversion:9',
                        '-out:' + str(binary), *map(str, sources)], cwd=ROOT, env=env, check=True)
    defaults = ['40', 'Builds/BotBenchmark.json', 'baseline', '100', '0', '']
    defaults[:len(arguments)] = arguments
    return subprocess.run([str(mono), str(binary), *defaults], cwd=ROOT, env=env).returncode


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--unity', choices=('2022', '6'), default=None,
                        help='Select Unity 2022.3.62f1 or 6000.6.5f1 (default: first installed).')
    parser.add_argument('--dry-run', action='store_true', help='Print the Unity command without starting it.')
    parser.add_argument('--headless', action='store_true', help='Disable graphics; do not use for rendering tests.')
    parser.add_argument('command', choices=COMMANDS, nargs='?', default='open')
    parser.add_argument('arguments', nargs=argparse.REMAINDER)
    args = parser.parse_args(argv)
    system = 'Windows' if os.name == 'nt' else platform.system()
    use_six = args.unity == '6'
    if not use_six:
        try:
            editor = find_editor(ROOT)
        except FileNotFoundError:
            if args.unity or os.environ.get('UNITY_EDITOR'):
                raise
            use_six = True
        else:
            if not args.unity and '6000.6.5f1' in editor.parts:
                use_six = True
    if use_six:
        editor = find_editor(ROOT / 'Tools/Unity6')
    project = ROOT / 'Library/Unity6' if use_six else ROOT
    env = os.environ.copy()
    # Let all Android device scripts find adb from this machine's installation.
    player = editor_data(editor) / 'PlaybackEngines/AndroidPlayer'
    sdk = Path(env.get('ESCAPEWAY_ANDROID_SDK', str(player / 'SDK')))
    env['PATH'] = str(sdk / 'platform-tools') + os.pathsep + env.get('PATH', '')
    if args.command == 'doctor':
        print('Project:', project)
        print('Unity:', editor)
        for module in ('AndroidPlayer', 'WindowsStandaloneSupport', 'LinuxStandaloneSupport'):
            location = editor_data(editor) / 'PlaybackEngines' / module
            print(module + ':', 'installed' if location.is_dir() else 'not installed (add in Unity Hub)')
        return 0
    if args.command == 'benchmark':
        return benchmark(editor, args.arguments, env)
    if args.command.startswith('validate'):
        scripts = {'validate': 'v04_device.py', 'validate-v04': 'v04_device.py',
                   'validate-v03': 'overhaul_device.py', 'validate-immersive': 'immersive_device.py'}
        return subprocess.run([sys.executable, str(ROOT / 'Tools' / scripts[args.command]),
                               *args.arguments], cwd=ROOT, env=env).returncode
    if args.command == 'install':
        adb = shutil.which('adb', path=env['PATH'])
        if not adb:
            raise FileNotFoundError('Install Android Build Support in Unity Hub, or add adb to PATH.')
        subprocess.run([adb, 'install', '-r', str(ROOT / 'Builds/Android/EscapeWay-MVP.apk')],
                       env=env, check=True)
        return subprocess.run([adb, 'shell', 'am', 'start', '-n',
                               'com.beyond.escapeway/com.unity3d.player.UnityPlayerActivity'], env=env).returncode
    if use_six:
        project = unity6_project(ROOT, dry_run=args.dry_run)
    command = unity_command(args.command, project, editor, system, args.headless)
    print(subprocess.list2cmdline(command) if system == 'Windows' else shlex.join(command), flush=True)
    if args.dry_run:
        return 0
    (ROOT / 'Builds/Logs').mkdir(parents=True, exist_ok=True)
    results = None
    if args.command in ('test', 'playtest', 'smoke'):
        env['ESCAPEWAY_TEST_DATA_DIR'] = str(ROOT / 'Builds/TestUserData')
        results = Path(command[command.index('-testResults') + 1])
        results.unlink(missing_ok=True)
    if args.command in ('build', 'probe'):
        env.setdefault('GRADLE_USER_HOME', str(Path.home() / '.cache/escapeway/gradle'))
        subprocess.run([sys.executable, str(ROOT / 'Tools/configure_gradle.py')], env=env, check=True)
    status = subprocess.run(command, cwd=project, env=env).returncode
    if status == 0 and results is not None:
        if not results.is_file():
            print('Unity did not write fresh test results: ' + str(results), file=sys.stderr)
            return 1
        report = ET.parse(results).getroot()
        if int(report.get('failed', '0')) or int(report.get('total', '0')) == 0:
            return 2
    return status


if __name__ == '__main__':
    try:
        sys.exit(main())
    except (FileNotFoundError, subprocess.CalledProcessError, ValueError) as error:
        print('EscapeWay:', error, file=sys.stderr)
        sys.exit(1)
