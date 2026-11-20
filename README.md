# Escape Way

Escape Way is a portrait board game against an offline bot. The game interface is in Persian. The editor tools and this guide are in English.

## Design in Unity

1. In Unity Hub, add **`GAME DEVELOPERS/EscapeWay`** and open it with **Unity 2022.3.62f1**.
2. Select **Escape Way → UI Design** and click a screen. The Canvas and arena are visible in Edit Mode.
3. Set Game view to **9:16** or **9:20**. Select an element in Hierarchy and edit it in the Inspector. In Scene view, press **F** to frame the selection or **T** to use the Rect Tool.

On Windows, double-click `Design-UI-Windows.cmd` to open the workspace using Unity's default Hub installation. For a custom installation, set `UNITY_EDITOR` to the full path to `Unity.exe`. The Unity Hub and design launcher routes require only the editor.

| Screen | Shared source under `Assets/EscapeWay` |
| --- | --- |
| Home, mode, characters, match setup | `Prefabs/MainMenuUI.prefab` |
| Settings, victory, defeat | `Prefabs/UI/` |
| Match HUD and 3D arena | `Scenes/Match.unity` and `Prefabs/V04/SoloMatch.prefab` |

Edit anchors, spacing, colors, sprites, and text styles in the Inspector. For a screen in `UIDesign.unity`, apply your design overrides to the shared prefab so they appear in the game. Keep preview visibility overrides in the preview scene. Save match changes in `Match.unity` or apply them to `SoloMatch.prefab` to share them with its other instances. Keep interactive object names and presenter references.

Use **Escape Way → Play Game** to test the flow. Save scenes, prefabs, assets, and their `.meta` files together in Git.

## Offline campaign

Choose **مراحل** on the mode screen. The campaign has ten stages across Forest, Volcano, Ice, Shadow City, and Neon. Winning a stage unlocks the next one. Replays, shop purchases, character XP, and the active campaign match are kept in a separate local profile.

The absolute difference between each player's two opening dice sets their bomb quota. Equal dice give a quota of zero. Each bomb also requires a purchased item and damages one selected wall based on its starting health. On each turn, move one cell up, down, left, or right, or use a wall, bomb, or item. Environmental portals and the portal item can carry you farther. Stages 1–5 target the opposite edge and stages 6–10 target the center. Each player starts with twelve walls. The match HUD counts reserves and intact walls together. A player loses when this count reaches zero, and repairing a destroyed wall adds it back to the count. The campaign profile awards 100 XP and 30 coins for a win, or 40 XP and 10 coins for a completed loss. Leaving a stage early gives no reward. XP affects the selected character's appearance at 200 and 500 XP.

The stage definitions live in `Assets/EscapeWay/Settings/CampaignCatalog.asset`. **Escape Way → UI Design** opens the editable campaign screens. **Escape Way → Test Arena** runs any of the ten stages with sample inventory in an isolated editor session.

## Test and build

The command-line tools below require Python 3.11 or later.

| Task | Windows | Linux |
| --- | --- | --- |
| Play in Unity | `Run-Windows.cmd play` | `./run.sh play` |
| Edit Mode tests | `Run-Windows.cmd test` | `./run.sh test` |
| Play Mode tests | `Run-Windows.cmd playtest` | `./run.sh playtest` |
| Build Android | `Run-Windows.cmd build` | `./run.sh build` |
| Build desktop player | `Run-Windows.cmd build-windows` | `./run.sh build-linux` |

The **Escape Way → Build** menu also exposes the build commands. Install Android Build Support, SDK, NDK, and OpenJDK through Unity Hub to build Android. For desktop builds, install support for the target platform. Results and logs go to the Unity project's `Builds` directory.

For an offline handoff, run `python "GAME DEVELOPERS/EscapeWay/Tools/package_project.py"` from the repository root. Share the ZIP from the root `Builds` directory. Open the same project path after extraction.
