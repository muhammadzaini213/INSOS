# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

The canonical project guide is `AGENTS.md` (architecture, init flow, systems, conventions, CI). It is imported here so it stays the single source of truth — update it rather than duplicating content in this file.

@AGENTS.md

## Additions not covered in AGENTS.md

### Commands
- Restore the formatter once: `dotnet tool restore`, then `dotnet csharpier .` before committing.
- There is no CLI build, lint or test step. Compiling, play-testing and building require the Unity 2022.3.62f3 Editor; CI builds via `BuildScript.Build` (see AGENTS.md → CI/CD).

### Checkpoint system (`Slafurry.System.Checkpoint`)
Progress/resume system separate from `Save`:
- `CheckpointManager` (`GameSystem<CheckpointManager>`, `Priority = 5`) stores per-section data in **PlayerPrefs** as JSON. Keys: `Checkpoint_Section{n}` (resume scene + gender), `SectionSaveData_{n}` (`SectionSaveData`: completed scenes, items, tasks, flags, stats), `LastPlayedSection`.
- Default section start scenes are hardcoded in `CheckpointManager._defaultScenes` (`01_Section 1/2/3`) — update this if section entry scenes are renamed.
- `SceneCheckpoint` (Game/Checkpoint) auto-saves on scene load; `CheckpointTrigger` (Game/Trigger/Primitive) saves from triggers; menu wiring lives in `UI/Menu/` (`ActivitySelectionMenu`, `ContinueButton`, `ResetProgressButton`, `CheckpointButtons`).
- Public methods are parameterless-friendly (`LoadSection1Scene()`, `SaveCheckpointSection2()`, `ResetSection3()` …) so they can be wired from Inspector `UnityEvent`s; keep that shape when adding methods.
- Full API: `Assets/_Game/00_Scripts/System/Checkpoint/README.md`. Root-level `CHECKPOINT_*.md`, `SECTION_SAVE_DATA.md`, `UNITYEVENT_SUPPORT.md` and `Docs/` are historical implementation notes — verify against the code before trusting them.

### Scene/prefab edits
Most gameplay wiring (triggers, dialog buckets, UnityEvent hookups, section flow) lives in `.unity` scenes and prefabs, not in C#. When a behavior isn't found in scripts, grep the YAML in `Assets/_Game/04_Scenes/` and `01_Objects/` for the script's GUID (from its `.meta`) or method name.
