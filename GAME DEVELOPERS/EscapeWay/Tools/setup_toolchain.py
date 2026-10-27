#!/usr/bin/env python3
"""Install this project's pinned Linux Android tooling without changing global Java/SDK.

Requires Unity 2022.3.62f1, 7z and cpio. Existing installed tools are reused.
Archive hashes are pinned in Documentation/ToolchainArchives.json.
"""
import gzip
import hashlib
import json
import os
from pathlib import Path
import shutil
import stat
import subprocess
import sys
import zipfile
from download_file import download

ROOT = Path(__file__).resolve().parents[1]
CACHE = Path.home() / '.cache/escapeway'
TOOLS = CACHE / 'tools/android'
PLAYER = Path(os.environ.get('UNITY_EDITOR', str(Path.home() / 'Unity/Hub/Editor/2022.3.62f1/Editor/Unity'))).parent / 'Data/PlaybackEngines/AndroidPlayer'
HASHES = {r['archive']: r['sha256'] for r in json.loads((ROOT / 'Documentation/ToolchainArchives.json').read_text())}


def archive(name, url):
    path = download(url, CACHE / 'downloads' / name, 6)
    if name in HASHES and hashlib.file_digest(path.open('rb'), 'sha256').hexdigest() != HASHES[name]:
        raise RuntimeError('Checksum mismatch: ' + name)
    return path


def unzip(path, destination):
    destination.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(path) as z:
        links = []
        for item in z.infolist():
            target = destination / item.filename
            if not target.resolve().is_relative_to(destination.resolve()):
                raise RuntimeError('Invalid archive path')
            mode = item.external_attr >> 16
            if stat.S_ISLNK(mode):
                links.append((target, z.read(item).decode()))
                continue
            z.extract(item, destination)
            if mode:
                os.chmod(target, stat.S_IMODE(mode))
        for target, relative in links:
            target.parent.mkdir(parents=True, exist_ok=True)
            target.symlink_to(relative)


def main():
    if sys.platform != 'linux':
        from unity import find_editor, editor_data
        player = editor_data(find_editor()) / 'PlaybackEngines/AndroidPlayer'
        suffix = '.exe' if sys.platform == 'win32' else ''
        required = [player / 'SDK/platform-tools' / ('adb' + suffix),
                    player / 'OpenJDK/bin' / ('java' + suffix),
                    player / 'NDK' / ('ndk-build.cmd' if sys.platform == 'win32' else 'ndk-build')]
        missing = [str(p) for p in required if not p.is_file()]
        if missing:
            raise SystemExit('Install Android Build Support, SDK & NDK Tools and OpenJDK '
                             'for Unity 2022.3.62f1 through Unity Hub. Missing: ' + ', '.join(missing))
        print('Unity Hub Android tools are ready:', player)
        return
    TOOLS.mkdir(parents=True, exist_ok=True)
    if not (PLAYER / 'UnityEditor.Android.Extensions.dll').exists():
        p = archive('android.pkg', 'https://download.unity3d.com/download_unity/4af31df58517/MacEditorTargetInstaller/UnitySetup-Android-Support-for-Editor-2022.3.62f1.pkg')
        PLAYER.mkdir(parents=True, exist_ok=True)
        reader = subprocess.Popen(['7z', 'x', str(p), '-so', 'TargetSupport.pkg.tmp/Payload'], stdout=subprocess.PIPE)
        uncompressed = subprocess.Popen(['gzip', '-dc'], stdin=reader.stdout, stdout=subprocess.PIPE)
        reader.stdout.close()
        subprocess.run(['cpio', '-idm', '--quiet', '--no-absolute-filenames', '-f', './Variations/*/x86/*', './Variations/*/x86_64/*', './Variations/*/armeabi-v7a/*', './Variations/*/armv9/*'], stdin=uncompressed.stdout, cwd=PLAYER, check=True)
        uncompressed.stdout.close()
        if uncompressed.wait() or reader.wait(): raise RuntimeError('Android module extraction failed')
        p.unlink()
    entries = [
        ('jdk.zip', 'https://download.unity3d.com/download_unity/open-jdk/open-jdk-linux-x64/jdk11.0.14.1-1_c17a2ae6fe1b4281fb613fed32027cf93e0251795387941bd8c1fcb6c74f9db4.zip', 'OpenJDK', None),
        ('ndk.zip', 'https://redirector.gvt1.com/edgedl/android/repository/android-ndk-r23b-linux.zip', 'NDK', 'android-ndk-r23b'),
        ('buildtools.zip', 'https://redirector.gvt1.com/edgedl/android/repository/build-tools_r34-linux.zip', 'SDK/build-tools/34.0.0', 'android-14'),
        ('platform.zip', 'https://redirector.gvt1.com/edgedl/android/repository/platform-34-ext7_r02.zip', 'SDK/platforms/android-34', 'android-34'),
        ('commandline.zip', 'https://redirector.gvt1.com/edgedl/android/repository/commandlinetools-linux-8092744_latest.zip', 'SDK/cmdline-tools/6.0', 'cmdline-tools'),
    ]
    for name, url, relative, top in entries:
        destination = TOOLS / relative
        if destination.exists(): continue
        p = archive(name, url)
        if top:
            staging = CACHE / ('extract-' + name)
            unzip(p, staging); destination.parent.mkdir(parents=True, exist_ok=True)
            shutil.move(staging / top, destination); shutil.rmtree(staging)
        else:
            unzip(p, destination)
        p.unlink()
    existing_sdk = Path.home() / 'Android/Sdk'
    platform_tools = TOOLS / 'SDK/platform-tools'
    version_file = platform_tools / 'source.properties'
    if platform_tools.is_symlink() or not version_file.exists() or '32.0.0' not in version_file.read_text():
        subprocess.run([sys.executable, str(ROOT / 'Tools/pin_platform_tools.py')], check=True)
    # The standalone Google ZIP has no package.xml. Register the actual installed
    # version so Unity can detect it without querying remote repository manifests.
    metadata = TOOLS / 'SDK/cmdline-tools/6.0/package.xml'
    if not metadata.exists():
        metadata.write_text('''<?xml version="1.0" encoding="UTF-8"?>
<repository xmlns="http://schemas.android.com/repository/android/common/02" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:generic="http://schemas.android.com/repository/android/generic/02">
<localPackage xmlns="" path="cmdline-tools;6.0" obsolete="false"><type-details xsi:type="generic:genericDetailsType"/><revision><major>6</major><minor>0</minor><micro>0</micro></revision><display-name>Android SDK Command-line Tools 6.0</display-name></localPackage></repository>
''')
    if (existing_sdk / 'licenses').exists(): shutil.copytree(existing_sdk / 'licenses', TOOLS / 'SDK/licenses', dirs_exist_ok=True)
    for name in ['OpenJDK', 'SDK', 'NDK']:
        if not (PLAYER / name).exists(): (PLAYER / name).symlink_to(TOOLS / name, target_is_directory=True)
    print('Pinned Android tooling is ready:', TOOLS)


if __name__ == '__main__': main()
