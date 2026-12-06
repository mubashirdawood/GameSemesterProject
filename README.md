# The Escape Puzzle — Village Time Escape

CSC495 Game Development (Fall 2026) · Assignment 03 · 60% Semester Game Project Milestone

| | |
|---|---|
| **Genre** | Third-person 3D puzzle adventure (escape-room style) |
| **Unity version** | 6000.6.10f1 (Unity 6, Universal Render Pipeline) |
| **Platform** | Windows 64-bit, keyboard + mouse |
| **Git repository** | https://github.com/mubashirdawood/GameSemesterProject |

## Group roster

| Member | Registration No. | Role |
|---|---|---|
| **Mubashir Dawood (Group Leader)** | SP24-BSE-045 | Puzzle & gameplay programming |
| M. Faisal | SP24-BSE-0__ | Level & environment design |
| M. Usman | SP24-BSE-0__ | Character, camera, UI & testing |

## Repository layout

| Path | Contents |
|---|---|
| `Assets/`, `Packages/`, `ProjectSettings/` | Unity project source (open with Unity 6000.6.10f1) |
| `Assets/VillageTimeEscape/` | The team's own scripts, scenes, editor tools and items |
| `Docs/` | Presentation (PPTX), updated GDD (PDF), progress report (PDF), screenshots |
| Release `v0.6-milestone` | `TheEscapePuzzle_Windows.zip`, the complete playable Windows build |

## What's in the submission package (zip)

| Folder | Contents |
|---|---|
| `01_Presentation/` | PowerPoint deck (8 slides) |
| `02_Updated_GDD/` | Updated Game Design Document (PDF) with implementation status |
| `03_Progress_Report/` | Progress report (PDF, multi-page, with Unity screenshots) |
| `04_Executable_Build/TheEscapePuzzle_Windows/` | Playable Windows build |
| `05_Unity_Project_Source/` | `Assets/`, `Packages/`, `ProjectSettings/` (no Library/Temp/Logs) |
| `06_Screenshots/` | Scene and game-view screenshots used in the documents |

## How to run the game

1. Download **`TheEscapePuzzle_Windows.zip`** from the release [v0.6-milestone](https://github.com/mubashirdawood/GameSemesterProject/releases/tag/v0.6-milestone) and extract it. (In the submission package the same build is in `04_Executable_Build/TheEscapePuzzle_Windows/`.)
2. Keep `TheEscapePuzzle.exe` together with `TheEscapePuzzle_Data/`, `MonoBleedingEdge/`, `D3D12/` and the `.dll` files in the same folder.
3. Double-click `TheEscapePuzzle.exe`.

To open the source: Unity Hub → **Add project from disk** → choose `05_Unity_Project_Source` → open with Unity 6000.6.10f1. The first import takes a while because Unity rebuilds the Library folder.

## Controls

| Input | Action |
|---|---|
| W A S D | Move |
| Mouse | Look / orbit camera |
| Scroll wheel | Zoom camera |
| Left Shift | Run |
| Space | Jump / confirm |
| E | Interact (pick up, open, use, light) |
| Tab or I | Inventory |
| 0–9, Enter, Backspace | Type on keypads |
| G | Show / hide guide marker |
| Esc / Right mouse | Close panel / pause |

## Scenes to demonstrate

1. **`Assets/VillageTimeEscape/Scenes/SampleScene.unity`**: Chapter 1, the village. It has four connected levels:
   - Level 1 *The Forgotten Key*: brass key → wooden house
   - Level 2 *The Steel Door*: carved code → keypad → Keeper's house
   - Level 3 *The Clockmaker's Secret*: iron key → drawers → padlocked chest → torn page + watchtower → safe
   - Level 4 *The Lightkeeper's Trial*: fuse → fuse box → light four lamps in the riddle's order → great gate opens
2. **`Assets/VillageTimeEscape/Scenes/Chapter2_FrozenPass.unity`**: Chapter 2. Walk through the open gate and the game fades into this scene, keeping your inventory.

In the editor, the **VTE Test** menu (play mode) has teleport and give-item shortcuts for a quick demo.

## Third-party asset packs (not in the repository)

To keep the repository small, these free Asset Store packs (≈2.3 GB) are not uploaded: MyDreamGameStudio (Medieval Village Pack), FlipGameDev (Terrain & Grass Pack), FantasyEnvironments, Medieval houses, HDRP_Oak_Tree, Polytope Studio, Snow Mountain, Hill Rock Mountain Terrain, Mountain Terrain rocks and tree. All the team's code, scenes, items and the Escape Puzzle Kit are included, so the project compiles. Without the packs some environment objects appear pink or missing in the editor. **The Windows build in the release contains everything and plays normally.**

## Known limitations (60% milestone)

- Chapter 2 is a blockout with an intro only. It has no puzzles yet.
- There's no main menu, settings or save/load yet, so the game always starts at Level 1.
- Puzzle codes are fixed, not randomised.
- There's no background music or ambience yet; only puzzle sound effects play.
- Some house interiors are dark from certain camera angles.
