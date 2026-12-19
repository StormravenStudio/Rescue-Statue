# Implementation Plan: Rescue Statue

**Branch**: `001-rescue-statue` | **Date**: 2026-12-18 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/001-rescue-statue/spec.md`, built from `docs/PRD.md` (approved by the customer on 2026-12-18; scenario review confirmed 2026-12-18).

## Summary

One new building, the Rescue Statue: a 2×2 sculpture made at the sculptor's table. It
teleports the colony's own downed pawns (colonists, slaves, colony animals) on its map to a
free cell next to its base. In auto mode it acts on its own every rare tick (250 ticks) for
pawns close to death. In manual mode the player picks the pawn with a targeting gizmo. It
has limited charges that come back one at a time, and three upgrades that colonists haul to
it, each raising charges, cutting the cooldown and changing the texture.

How we build it: XML Defs plus one building class `Building_RescueStatue` (a subclass of
vanilla `Building_Art`). That class holds all the statue's state, ticks on `TickRare`, gives
the gizmos and the inspect text, swaps its graphic per stage, and holds delivered upgrade
materials in a `ThingOwner`. There are also a static `RescueUtility` (eligibility,
close-to-death test, landing cell, the move itself), a `PlaceWorker_OnePerMap`, and a
`WorkGiver` that hands out vanilla `HaulToContainer` jobs for upgrade materials. The stage
table (charges, cooldown, upgrade cost, texture) lives in a `DefModExtension` on the
ThingDef, so every number is tunable in XML. **No Harmony patches** are needed in v1 (see
research.md R10). Harmony stays a dependency, as approved.

## Technical Context

**Language/Version**: C# (LangVersion latest), `net10.0`, matching RimWorld 1.7's runtime

**Primary Dependencies**: `Krafs.Rimworld.Ref` 1.7.4984-unstable (game reference), Harmony 3.0 (compile-time only, from the Harmony mod's 1.7 assembly, as in TattooMagic's net10.0 half). No patches in v1.

**Storage**: RimWorld's Scribe system. All statue state is saved in `Building_RescueStatue.ExposeData`. A minified statue keeps it, because the MinifiedThing saves its inner thing in full.

**Testing**: Pickle (in-game BDD tests, RimWorld 1.7), run unattended through `_studio/scripts/run-tests.ps1`. Custom steps go in a steps project whose DLL builds to `Pickle/Assemblies/`, following `_studio/templates/pickle-steps/`. Manual checks cover what Pickle can't reach (looks, flash, frame rate, the targeting UI).

**Target Platform**: RimWorld 1.7 (Windows/Mac/Linux). Core only; Ideology optional.

**Project Type**: RimWorld mod: `About/`, `Defs/`, `Languages/`, `Textures/`, `Source/` (one C# project), `Assemblies/` (build output), `Pickle/`.

**Performance Goals**: The auto check runs at most once per 250 ticks per statue, over `map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer)` filtered to downed pawns. No per-frame work. No allocation in the hot path apart from a reused list.

**Constraints**: Zero console errors and warnings with and without Ideology (SC-001). Works when added to an existing save. Never heals (constitution IV). Numbers exactly as approved (constitution III). Original textures only.

**Scale/Scope**: 1 ThingDef (plus its generated recipe), 1 WorkGiverDef, 1 DefModExtension, about 6 C# classes, 4 textures plus a UI icon set, 1 Keyed file. One statue per map, any number of maps.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Applies? | Assessment |
|---|---|---|
| I. RimWorld 1.7 Only | Yes | **PASS**: `About.xml` lists only 1.7. The csproj targets only net10.0 and builds to `Assemblies/`. No LoadFolders, no version folders. |
| II. Content First, Patch Last | Yes | **PASS**: everything uses extension points: ThingDef/recipeMaker, a Building subclass, a PlaceWorker, gizmos, a WorkGiver with the vanilla `HaulToContainer` job, and a DefModExtension. **Zero Harmony patches** (R10). The entry point still creates one Harmony instance and calls `PatchAll` so later features have one place to add patches. |
| III. Faithful to the Approved PRD | Yes | **PASS**: the cost (500 stony stuff, 500 silver, 50 jade), Artistic 7, no research, one per map, who is eligible, both modes, toggles that apply only in auto mode, the charge/cooldown/upgrade table and the four looks are all built as approved. The numbers live in the ThingDef and its `RescueStatueExtension` (data-model.md). Two literal readings are recorded in research.md R4 (colony mechanoids and Anomaly ghouls are not "colonists, slaves or colony animals", so they are not eligible). They don't change scope, but they are flagged to the owner. |
| IV. Move, Never Heal | Yes | **PASS**: a rescue sets `pawn.Position` and calls `Notify_Teleported`, nothing else (R6). It never touches hediffs, needs or equipment. The landing cell is a standable, reachable cell next to the footprint, or the nearest such cell (R7). A charge is spent only after the move succeeds. There is a flash and a message. |
| V. Save-Safe and Quiet | Yes | **PASS**: every field is scribed, and the delivered materials are a scribed `ThingOwner`. Ticking is `TickRare` only. Ideology checks go through `ModsConfig.IdeologyActive`. No new DefOf for DLC defs. Removing the mod drops the statue with the usual missing-def warnings. |
| VI. Tested In Game | Yes | **PASS (planned)**: quickstart.md maps every acceptance scenario to a Pickle scenario or a numbered manual check. The QA Analyst writes the tests before code. One master test save (owner decision 2026-12-18 21:11): the test steps build `Pickle/Fixtures/rescue-statue-base.rws` from a definition in code when it is missing or stale, and every scenario loads it fresh (qa-report.md, "Fixture: one master test save"). |

No violations, so Complexity Tracking is empty.

*Post-Phase 1 re-check*: the data model adds one building class implementing `IThingHolder`
and `INotifyHauledTo` (vanilla interfaces), a DefModExtension, a PlaceWorker and a
WorkGiver. There are still no patches and no DLC-only references. The table above still holds.

## Project Structure

### Documentation (this feature)

```text
specs/001-rescue-statue/
├── plan.md              # This file
├── research.md          # Phase 0: technical decisions
├── data-model.md        # Phase 1: state, stage table, transitions
├── quickstart.md        # Phase 1: how to verify (Pickle + manual), scenario map
├── contracts/
│   ├── defs-contract.md      # ThingDef / extension / WorkGiverDef shapes
│   ├── gizmos-and-text.md    # gizmos, inspect text, messages, Keyed strings
│   └── test-hooks.md         # what the custom Pickle steps may call
└── tasks.md             # Phase 2 (/speckit-tasks), not created here
```

### Source Code (repository root)

```text
About/
├── About.xml                         # exists: 1.7 only, Harmony dependency
└── Preview.png                       # needed before the public release (step 10)

Assemblies/                           # build output (RescueStatue.dll), not authored

Defs/
├── ThingDefs_Buildings/
│   └── RescueStatue.xml              # the statue ThingDef + RescueStatueExtension
└── WorkGiverDefs/
    └── RescueStatue_WorkGivers.xml   # haul upgrade materials (Hauling work type)

Languages/English/Keyed/
└── RescueStatue.xml                  # every player-facing string (contracts/gizmos-and-text.md)

Textures/Things/Building/RescueStatue/
├── RescueStatue_Brown.png            # stage 0: plain brown tree
├── RescueStatue_Silver.png           # stage 1: plain silver tree
├── RescueStatue_Gold.png             # stage 2: silver with gold lines
└── RescueStatue_Jade.png             # stage 3: silver, gold lines, green swirls
Textures/UI/Commands/RescueStatue/
├── Rescue.png  ModeAuto.png  ModeManual.png
├── ToggleSlaves.png  ToggleAnimals.png
└── Upgrade.png  CancelUpgrade.png

Source/
├── RescueStatue.csproj               # net10.0 only, output ..\Assemblies\ (TattooMagic's 1.7 half)
├── RescueStatueMod.cs                # [StaticConstructorOnStartup]: Harmony instance + PatchAll (no patches yet)
├── RescueStatueExtension.cs          # DefModExtension: stage table, check interval, thresholds
├── Building_RescueStatue.cs          # state, TickRare, recharge, auto check, gizmos, inspect text,
│                                     #   stage graphic, IThingHolder + INotifyHauledTo, ExposeData
├── RescueUtility.cs                  # IsEligible, IsCloseToDeath, IsInBed, TryFindLandingCell, DoRescue
├── PlaceWorker_OnePerMap.cs          # refuses a second statue (or install blueprint) on a map
├── WorkGiver_HaulToRescueStatue.cs   # hands out HaulToContainer jobs for missing upgrade materials
└── RescueStatueDefOf.cs              # [DefOf] for our own defs only

Pickle/
├── Features/
│   ├── loads-cleanly.feature         # QA Analyst
│   └── rescue-statue.feature         # QA Analyst
├── Steps/                            # custom steps project (net10.0), output ..\Assemblies\
│   ├── RescueStatueSteps.csproj
│   └── *.cs                          # MasterMap (definition), MasterBuild, MasterSaveSteps, story steps
├── Assemblies/                       # step DLL build output
└── Fixtures/                         # master test save, built by the steps on demand (owner decision
                                      # 2026-12-18 21:11): rescue-statue-base.rws + .fingerprint.txt stamp;
                                      # gitignored, lands in the game's copy of the mod, never uploaded
```

**Structure Decision**: one RimWorld mod project following the scaffold the repo already
has (`About/`, `Defs/`, `Languages/`, `Patches/`, `Source/`, `Textures/`), with the 1.7
assembly straight in `Assemblies/` as the repo's CLAUDE.md requires. `Patches/` stays empty
(no XML patches needed). The Pickle steps project is separate so the shipped DLL has no test
code and no dependency on Pickle.

## Complexity Tracking

*No entries: the Constitution Check found no violations.*
