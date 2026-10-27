#!/usr/bin/env bash
set -euo pipefail
project_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
unity_editor="${UNITY_EDITOR:-$HOME/Unity/Hub/Editor/2022.3.62f1/Editor/Unity}"
mkdir -p "$project_dir/Builds/Logs"
cd "$project_dir"
export GRADLE_USER_HOME="${GRADLE_USER_HOME:-$HOME/.cache/escapeway/gradle}"
python3 "$project_dir/Tools/configure_gradle.py"
case "${1:-open}" in
  open) exec "$unity_editor" -projectPath "$project_dir" ;;
  prepare) exec "$unity_editor" -batchmode -nographics -quit -projectPath "$project_dir" -executeMethod EscapeWay.Editor.V04Builder.Generate -logFile "$project_dir/Builds/Logs/generate.log" ;;
  v04) exec "$unity_editor" -batchmode -nographics -quit -projectPath "$project_dir" -executeMethod EscapeWay.Editor.V04Builder.Generate -logFile "$project_dir/Builds/Logs/v04-generate.log" ;;
  benchmark) shift; exec "$project_dir/Tools/benchmark_bot.sh" "$@" ;;
  validate-v04) shift; exec python3 "$project_dir/Tools/v04_device.py" "$@" ;;
  validate-immersive) shift; exec python3 "$project_dir/Tools/immersive_device.py" "$@" ;;
  probe) exec "$unity_editor" -batchmode -nographics -quit -projectPath "$project_dir" -executeMethod EscapeWay.Editor.AndroidProbe.Build -logFile "$project_dir/Builds/Logs/android-probe.log" ;;
  build) exec "$unity_editor" -batchmode -nographics -quit -projectPath "$project_dir" -executeMethod EscapeWay.Editor.ProjectBuilder.BuildAndroid -logFile "$project_dir/Builds/Logs/android-build.log" ;;
  test) exec "$unity_editor" -batchmode -nographics -projectPath "$project_dir" -runTests -testPlatform EditMode -testFilter EscapeWay.Tests -testResults "$project_dir/Builds/TestResults.xml" -logFile "$project_dir/Builds/Logs/editmode-tests.log" ;;
  playtest) exec "$unity_editor" -batchmode -nographics -projectPath "$project_dir" -runTests -testPlatform PlayMode -testFilter EscapeWay.Tests -testResults "$project_dir/Builds/PlayModeResults.xml" -logFile "$project_dir/Builds/Logs/playmode-tests.log" ;;
  simulate) exec "$unity_editor" -batchmode -nographics -quit -projectPath "$project_dir" -executeMethod EscapeWay.Editor.BalanceSimulation.Run -logFile "$project_dir/Builds/Logs/simulations.log" ;;
  review) exec "$unity_editor" -batchmode -force-glcore -quit -projectPath "$project_dir" -executeMethod EscapeWay.Editor.ArtReviewBuilder.Run -logFile "$project_dir/Builds/Logs/art-review.log" ;;
  install) adb install -r "$project_dir/Builds/Android/EscapeWay-MVP.apk"; adb shell am start -n com.beyond.escapeway/com.unity3d.player.UnityPlayerActivity ;;
  validate) shift; exec python3 "$project_dir/Tools/v04_device.py" "$@" ;;
  validate-v03) shift; exec python3 "$project_dir/Tools/overhaul_device.py" "$@" ;;
  *) echo "Usage: $0 {open|prepare|v04|probe|test|build|playtest|simulate|benchmark|review|install|validate|validate-v04|validate-immersive|validate-v03}" >&2; exit 2 ;;
esac
