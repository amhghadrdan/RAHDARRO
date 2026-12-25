import importlib.util
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

SPEC = importlib.util.spec_from_file_location('unity_launcher', Path(__file__).parents[1] / 'unity.py')
launcher = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(launcher)


class UnityLauncherTests(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory(prefix='EscapeWay project with spaces ')
        self.root = Path(self.temporary.name)
        (self.root / 'ProjectSettings').mkdir()
        (self.root / 'ProjectSettings/ProjectVersion.txt').write_text('m_EditorVersion: 2022.3.62f1\n')

    def tearDown(self):
        self.temporary.cleanup()

    def test_unity6_uses_shared_sources_but_separate_project_settings_and_packages(self):
        profile = self.root / 'Tools/Unity6'
        (profile / 'ProjectSettings').mkdir(parents=True)
        (profile / 'Packages').mkdir()
        (self.root / 'Packages').mkdir()
        (self.root / 'ProjectSettings/EditorBuildSettings.asset').write_text('shared scenes')
        (self.root / 'Packages/manifest.json').write_text('2022')
        (profile / 'ProjectSettings/ProjectVersion.txt').write_text('m_EditorVersion: 6000.6.5f1')
        (profile / 'Packages/manifest.json').write_text('6000')
        folder = launcher.unity6_project(self.root, dry_run=True)
        self.assertFalse(folder.exists())
        launcher.unity6_project(self.root)
        self.assertTrue((folder / 'Assets').samefile(self.root / 'Assets'))
        self.assertTrue((folder / 'Builds').samefile(self.root / 'Builds'))
        self.assertEqual('6000', (folder / 'Packages/manifest.json').read_text())
        self.assertEqual('2022', (self.root / 'Packages/manifest.json').read_text())
        self.assertEqual('shared scenes', (folder / 'ProjectSettings/EditorBuildSettings.asset').read_text())
        self.assertEqual(folder, launcher.unity6_project(self.root))

    def test_unity6_never_replaces_an_unrelated_assets_folder(self):
        (self.root / 'Library/Unity6/Assets').mkdir(parents=True)
        with self.assertRaisesRegex(ValueError, 'Expected'):
            launcher.unity6_project(self.root)

    def test_version_profiles_are_consistent(self):
        import json
        root = Path(__file__).resolve().parents[2]
        for folder, version, ugui in [(root, '2022.3.62f1', '1.0.0'),
                                       (root / 'Tools/Unity6', '6000.6.5f1', '2.6.0')]:
            self.assertIn('m_EditorVersion: ' + version, (folder / 'ProjectSettings/ProjectVersion.txt').read_text())
            deps = json.loads((folder / 'Packages/manifest.json').read_text())['dependencies']
            locked = json.loads((folder / 'Packages/packages-lock.json').read_text())['dependencies']
            self.assertEqual(ugui, deps['com.unity.ugui'])
            self.assertEqual(version.startswith('2022'), 'com.unity.textmeshpro' in deps)
            for name, value in deps.items():
                self.assertEqual(value, locked[name]['version'], name)

    def test_windows_hub_installation_under_program_files_is_discovered(self):
        editor = self.root / 'Program Files/Unity/Hub/Editor/2022.3.62f1/Editor/Unity.exe'
        editor.parent.mkdir(parents=True)
        editor.touch()
        found = launcher.find_editor(self.root, 'Windows', {'ProgramFiles': str(self.root / 'Program Files')})
        self.assertEqual(editor, found)

    def test_explicit_editor_override_is_not_silently_ignored_when_missing(self):
        with self.assertRaisesRegex(FileNotFoundError, 'UNITY_EDITOR'):
            launcher.find_editor(self.root, 'Windows', {'UNITY_EDITOR': str(self.root / 'missing.exe')})

    def test_explicit_editor_override_with_spaces_is_used(self):
        editor = self.root / 'Custom Unity.exe'
        editor.touch()
        self.assertEqual(editor, launcher.find_editor(self.root, 'Windows', {'UNITY_EDITOR': str(editor)}))

    def test_windows_build_keeps_paths_intact_and_selects_windows(self):
        editor = self.root / 'Program Files/Unity.exe'
        args = launcher.unity_command('build-windows', self.root, editor, 'Windows')
        self.assertEqual(str(editor), args[0])
        self.assertEqual(str(self.root), args[args.index('-projectPath') + 1])
        self.assertEqual('Win64', args[args.index('-buildTarget') + 1])
        self.assertNotIn('-force-glcore', args)
        self.assertIn('EscapeWay.Editor.DesktopBuilder.BuildWindows64', args)

    def test_android_build_selects_android_on_both_hosts(self):
        for host in ('Windows', 'Linux'):
            for command in ('build', 'check-android'):
                args = launcher.unity_command(command, self.root, Path('Unity'), host)
                self.assertEqual('Android', args[args.index('-buildTarget') + 1])
                self.assertIn('EscapeWay.Editor.ProjectBuilder.BuildAndroid' if command == 'build'
                              else 'EscapeWay.Editor.EditorLaunch.ValidateAndroid', args)

    def test_playmode_tests_render_and_wait_for_results_on_both_hosts(self):
        for host in ('Windows', 'Linux'):
            args = launcher.unity_command('playtest', self.root, Path('Unity'), host)
            self.assertIn('-runTests', args)
            self.assertNotIn('-quit', args)
            self.assertNotIn('-nographics', args)
            self.assertEqual(str(self.root / 'Builds/playtest-results.xml'), args[args.index('-testResults') + 1])

    def test_linux_graphics_runs_use_opengl(self):
        args = launcher.unity_command('smoke', self.root, Path('Unity'), 'Linux')
        self.assertIn('-force-glcore', args)
        self.assertIn('EscapeWay.Tests.DesktopSmokeTests', args)

    def test_interactive_play_is_not_started_in_batch_mode(self):
        args = launcher.unity_command('play', self.root, Path('Unity'), 'Windows')
        self.assertNotIn('-batchmode', args)
        self.assertNotIn('-quit', args)
        self.assertIn('EscapeWay.Editor.EditorLaunch.Play', args)

    def test_dry_run_does_not_start_unity_or_write_build_files(self):
        with patch.object(launcher, 'ROOT', self.root), \
             patch.object(launcher, 'find_editor', return_value=self.root / 'Unity.exe'), \
             patch.object(launcher.subprocess, 'run') as run:
            self.assertEqual(0, launcher.main(['--dry-run', 'build-windows']))
            run.assert_not_called()
            self.assertFalse((self.root / 'Builds').exists())

    def test_old_test_results_cannot_be_reported_as_a_new_success(self):
        result = self.root / 'Builds/test-results.xml'
        result.parent.mkdir()
        result.write_text('<test-run total="10" failed="0"/>')
        with patch.object(launcher, 'ROOT', self.root), \
             patch.object(launcher, 'find_editor', return_value=self.root / 'Unity.exe'), \
             patch.object(launcher.subprocess, 'run') as run:
            run.return_value.returncode = 0
            self.assertEqual(1, launcher.main(['test']))
            self.assertFalse(result.exists())
            self.assertEqual(str(self.root / 'Builds/TestUserData'),
                             run.call_args.kwargs['env']['ESCAPEWAY_TEST_DATA_DIR'])


if __name__ == '__main__':
    unittest.main()
