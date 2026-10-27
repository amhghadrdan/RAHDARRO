# Audit before rule changes

Baseline Git commit: c7dff85. Baseline Unity EditMode results are stored alongside this audit.

## Observed causes
- MatchEngine.Roll grants the dice sum as movement. An empty-board 8-cell crossing can win on the first turn. Center is only 4 cells away and compounds this.
- Bomb damage varies by cosmetic character (50/60/70/80). Double six forces a bomb, creating unequal power and loss of agency.
- MenuPresenter combines every setup step on one screen and presents character power as a selection advantage.
- BoardView uses a 45-degree rotated, steep isometric view. Cells become small diamonds; wall selection uses a broad .65 world-unit radius.
- MatchPresenter changes ownership immediately and shows a .65-second notice, then enables the next pawn without explicit acknowledgement. Rapid subsequent taps can therefore enter the opponent turn.
- Save v1 lacks an explicit ruleset version and handover state. Animation progress is not saved, although committed logical actions are.
- Rematch retains the original first player. No match-level balance telemetry or seeded match simulator exists.

## Working systems retained
Domain/Application/Infrastructure/Presentation boundaries, wall overlap/crossing constraints and occupancy-independent connectivity validation, checksum/backup saves, prepared mobile art, Persian font/RTL, three scenes, prefab generation, Android ARM64 pipeline.

## Dependency map
```mermaid
flowchart TD
 Menu[MenuPresenter: mode, cosmetics, clock, starting player] --> Config[MatchBalance / MatchConfig]
 Config --> Session[GameSession: monotonic time, pause and command gate]
 Input[MatchPresenter: selection, preview, confirmation, handover] --> Session
 Session --> Engine[MatchEngine: mode rules, turn ownership, resources]
 Engine --> Graph[BoardRules / BoardGraph: permanent topology and BFS]
 Engine --> State[MatchState: committed state and telemetry]
 State --> Save[MatchSaveStore: versioned checksum and backup]
 State --> Board[BoardView: camera, cells, walls, markers]
 State --> Input
 Tests[EditMode, PlayMode, seeded simulations, device input] --> Engine
 Tests --> Board
```

## Event order
Charge the active clock before command validation. At zero, timeout wins over a newly submitted command. A legal action accepted while time remains commits all logical changes synchronously, including immediate goal victory; animation cannot override it. A turn-changing action records handoverPending before saving, blocks further actions, and requires the new player to explicitly acknowledge. UI/animation do not grant turns or resources.
