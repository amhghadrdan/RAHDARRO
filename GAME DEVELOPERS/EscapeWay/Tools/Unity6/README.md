# Running EscapeWay with either Unity editor

Run these commands from `GAME DEVELOPERS/EscapeWay` with Python 3.11 or newer.

| Editor | Open | Build an Android APK |
| --- | --- | --- |
| 2022.3.62f1 | `python3 Tools/unity.py --unity 2022 open` | `python3 Tools/unity.py --unity 2022 build` |
| 6000.6.5f1 | `python3 Tools/unity.py --unity 6 open` | `python3 Tools/unity.py --unity 6 build` |

On Windows use `Tools\unity.cmd` in place of `python3 Tools/unity.py`. For an editor installed outside the Hub directories, set `UNITY_EDITOR` to its executable and specify the corresponding `--unity` option.

Unity 2022 opens the project root directly. The Unity 6 launcher prepares `Library/Unity6` with its own package graph, player settings and import cache. The two editors share the same `Assets` and `Builds` directories through directory links. Close one editor before switching to the other.

Edit scenes, prefabs and code in the shared assets. Keep common settings in the root project and version-specific overrides in `Tools/Unity6`. The launcher refreshes the generated settings on each launch. Both builds write to `Builds/Android`.
