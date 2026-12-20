---

description: "Task list for Rescue Statue (spec 001)"
---

# Tasks: Rescue Statue

**Input**: Design documents from `specs/001-rescue-statue/` (plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md). Built from `docs/PRD.md` (approved by the customer on 2026-12-18).

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/defs-contract.md, contracts/gizmos-and-text.md, contracts/test-hooks.md, quickstart.md

**Tests**: Constitution VI requires in-game tests. The Pickle feature files (`Pickle/Features/rescue-statue.feature`, `Pickle/Features/loads-cleanly.feature`) are written by the **QA Analyst** before any code (studio rules, step 5), from the scenario map in quickstart.md. The tasks below cover the **custom step code** the developer writes so those scenarios can run, one steps file per story. Do not edit the `.feature` files: if a test looks wrong, report it to the Lead Developer.

**Organization**: tasks are grouped by user story so each story can be built and tested on its own. The developer is called one phase at a time.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: can run in parallel (different files, no dependency on unfinished tasks)
- **[Story]**: which user story the task belongs to (US1–US6, from spec.md)
- Paths are relative to the repo root `E:/RimWorldDev/RescueStatue/`

## Rules that apply to every task

- RimWorld 1.7 only, `net10.0`, output to `Assemblies/` (constitution I). No `LoadFolders.xml`.
- No Harmony patches (research R10). No DLC-only defs or DefOfs; Ideology checks only through `ModsConfig.IdeologyActive` (constitution V).
- Every player-facing string is a Keyed string from contracts/gizmos-and-text.md. No hard-coded English in C#.
- All numbers come from the ThingDef and `RescueStatueExtension` (data-model.md), never from C# constants (constitution III).
- A rescue only moves the pawn; it never touches hediffs, needs or equipment (constitution IV, research R7).
- Pickle steps do all game access inside `OnMain(...)` (`E:/RimWorldDev/_studio/templates/pickle-steps/README.md`, rule 3).
- Commit after each phase with a message naming the task IDs. The privacy commit check must pass; never use `--no-verify`.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: projects that build, an empty mod that loads.

- [x] T001 Create `Source/RescueStatue.csproj`: `net10.0` only, LangVersion latest, `Krafs.Rimworld.Ref` 1.7.4984-unstable (ExcludeAssets runtime), Harmony 3.0 referenced from the Harmony mod's 1.7 assembly with `Private=false`, output `..\Assemblies\`, no `AppendTargetFrameworkToOutputPath`. Copy the 1.7 half of TattooMagic's csproj (`E:/RimWorldDev/TattooMagic/`), including the post-build copy of About, Assemblies, Defs, Languages, Textures and Pickle to `$(RimWorldModsPath)/RescueStatue` using `E:/RimWorldDev/Directory.Build.props`. Delete `Source/.gitkeep`.
- [x] T002 [P] Check `About/About.xml`: supportedVersions lists only 1.7, Harmony (brrainz.harmony) is a dependency and loads before this mod, packageId matches the repo. Fix only what's wrong.
- [x] T003 [P] Add `Assemblies/` build artefacts other than `RescueStatue.dll` (pdb, deps.json) and `Pickle/Steps/bin|obj` to `.gitignore` if not already covered; `Assemblies/RescueStatue.dll` and `Pickle/Assemblies/*.dll` are shipped/used and stay tracked per the studio convention in TattooMagic.
- [x] T004 Create `Pickle/Steps/RescueStatueSteps.csproj` from `E:/RimWorldDev/_studio/templates/pickle-steps/ReproSteps.csproj`: `net10.0`, references the game, Pickle's 1.7 assembly and `..\..\Assemblies\RescueStatue.dll` (all `Private=false`), output `..\Assemblies\`. Add an empty `Pickle/Steps/CommonSteps.cs` with the namespace and the `OnMain` helper pattern from the template README.
- [x] T005 `dotnet build` both projects (quickstart.md, "Build"): 0 errors.

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: the statue exists as a def and a class with all its saved state, so every story can build on it.

**⚠️ CRITICAL**: no user story work can begin until this phase is complete.

- [x] T006 [P] Create `Source/RescueStatueMod.cs`: `[StaticConstructorOnStartup]` static class that creates `new Harmony("daraynlb.rescuestatue")` and calls `PatchAll()` (research R10). No patches.
- [x] T007 [P] Create `Source/RescueStatueExtension.cs`: `DefModExtension` with the fields `checkIntervalTicks`, `healthThreshold`, `bleedOutHoursThreshold`, `autoSkipRadius`, `stages` per data-model.md `RescueStatueExtension.*`, and class `RescueStatueStage` with `labelKey`, `maxCharges`, `cooldownDays`, `upgradeCost` (`List<ThingDefCountClass>`), `texPath` per data-model.md `RescueStatueStage.*`. Implement `ConfigErrors()` with the validation rules in data-model.md (at least one stage, maxCharges ≥ 1, cooldownDays > 0, stages 1+ have a non-empty cost).
- [x] T008 [P] Create `Source/RescueStatueDefOf.cs`: `[DefOf]` class for our own defs only: `ThingDef RescueStatue`, `WorkGiverDef RescueStatue_HaulUpgradeMaterials` (the second can be added in T046 if preferred). Static constructor calls `DefOfHelper.EnsureInitializedInCtor`.
- [x] T009 Create `Defs/ThingDefs_Buildings/RescueStatue.xml` exactly as contracts/defs-contract.md, ThingDef `RescueStatue`: `ParentName="SculptureBase"`, thingClass, size (2,2), tickerType Rare, graphicData (drawSize 2.6,2.6), Stony only with costStuffCount 500, costList Silver 500 + Jade 50, recipeMaker with Artistic 7 and no research, paintable false, empty `thingSetMakerTags`/`tradeTags` (Inherit="False"), comps re-listed without Styleable (research R1), placeWorkers adding `RescueStatue.PlaceWorker_OnePerMap` after the inherited one, and the full `RescueStatueExtension` stage table. Write the player-facing description from the PRD. StatBases: at least the vanilla grand-sculpture level. Leave the placeWorker entry in but if `PlaceWorker_OnePerMap` doesn't exist yet, add a stub class in T010 so the def loads. Delete `Defs/.gitkeep`.
- [x] T010 [P] Create `Source/PlaceWorker_OnePerMap.cs` as a stub `PlaceWorker` that allows everything (filled in by T029), so the ThingDef resolves.
- [x] T011 Create `Source/Building_RescueStatue.cs`: `public class Building_RescueStatue : Building_Art` with `enum RescueMode { Auto, Manual }` and every field in data-model.md `Building_RescueStatue.*` (`stage`, `charges`, `rechargeTicks`, `mode`, `rescueSlaves`, `rescueAnimals`, `pendingStage`, `innerContainer`, `initialized`) and the derived members `Ext`, `Stage`, `MaxCharges`, `CooldownTicks`, `TicksToNextCharge`. `SpawnSetup`: when `!respawningAfterLoad && !initialized`, apply the defaults (charges = stage 0 maxCharges, Auto, both toggles on, pendingStage -1) and set `initialized`. `ExposeData`: scribe every field with the names in data-model.md (`Scribe_Deep` for `innerContainer`), and on `PostLoadInit` clamp `stage` and `charges` and repair the invariants in data-model.md "Validation / invariants". Construct `innerContainer` in the constructor. Expose the public read-only properties from contracts/test-hooks.md (`Stage`, `Charges`, `MaxCharges`, `CooldownTicks`, `RechargeTicks`, `TicksToNextCharge`, `Mode` get/set, `RescueSlaves`, `RescueAnimals`, `PendingStage`) and `DebugSetCharges(int n)` (clamped to 0..MaxCharges).
- [x] T012 [P] Create `Languages/English/Keyed/RescueStatue.xml` with every key in contracts/gizmos-and-text.md "Keyed list (minimum)" and the English texts given there. Delete `Languages/English/Keyed/.gitkeep`.
- [x] T013 [P] Create placeholder textures so the def loads without errors: `Textures/Things/Building/RescueStatue/RescueStatue_Brown.png`, `_Silver.png`, `_Gold.png`, `_Jade.png` (about 256×256, transparent background) and the seven icons in `Textures/UI/Commands/RescueStatue/` (plan.md). Make them yourself (for example with a small script outside the repo); original work only, nothing copied from the game or other mods. Final art is checked by M6/M7. Delete `Textures/.gitkeep`.
- [x] T056 [P] Create `Pickle/Steps/DefSteps.cs` with the custom steps used by `Pickle/Features/rescue-statue-defs.feature` (added 2026-12-18 after the first test run found no task covered them). The exact step texts and what each must check are in qa-report.md, "Defs (no save)". They read defs only, need no save, and run at the main menu (still inside `OnMain`). Everything they check already exists after T009, so they belong here, not in US4. The live-game recipe checks in T031 (`BuildSteps.cs`: a pawn's skill against the recipe, placement) stay there; don't duplicate these step texts in `BuildSteps.cs`. The scenario "US6 - the upgrade hauling job exists as a def" uses Pickle's stock `def {string} exists` and waits for T046 (it runs with T050).
- [x] T014 (Passed 2026-12-18 22:40 run: all of `loads-cleanly`, 0 errors and 0 Rescue Statue warnings; every `rescue-statue-defs.feature` scenario except the US6 hauling def, which waits for T046.) Build, deploy and confirm with the test-engineer's `loads-cleanly` run (or a manual launch log check) that the mod loads with 0 errors and 0 warnings involving Rescue Statue (SC-001; vanilla and DLC warnings are listed, not failed, per the owner decision of 2026-12-18 21:50, qa-report.md "Log rule"). With T056 done, the same run also covers every scenario in `rescue-statue-defs.feature` except "US6 - the upgrade hauling job exists as a def" (waits for T046).

**Checkpoint**: the statue def loads and can be spawned in dev mode with its default state.

---

## Phase 3: User Story 1 - Saving a downed colonist automatically (Priority: P1) 🎯 MVP

**Goal**: in auto mode the statue moves colonists who are close to death to a free cell next to it, one charge each, lowest health first, with a flash and a message, never healing.

**Independent Test**: quickstart.md rows US1-1 to US1-7: statue in Auto with charges, colonist downed far away at ≤10% health (or bleeding out), `DoAutoCheck()`, pawn next to the footprint, one charge fewer, hediffs unchanged, message posted.

### Implementation for User Story 1

- [x] T015 [US1] Create `Source/RescueUtility.cs` (public static class) with `IsCloseToDeath(Pawn p, RescueStatueExtension ext)` per research R6 (health ≤ `healthThreshold`, or bleeding and `HealthUtility.TicksUntilDeathDueToBloodLoss(p)` < `bleedOutHoursThreshold × GenDate.TicksPerHour`), using data-model.md `RescueStatueExtension.healthThreshold` and `RescueStatueExtension.bleedOutHoursThreshold`.
- [x] T016 [US1] In `Source/RescueUtility.cs`, add `IsEligible(Pawn p, Building_RescueStatue s, bool manual)` with step 1 of research R4 (alive, spawned, same map, downed) and the **colonist** kind check (`IsFreeNonSlaveColonist`, not `IsQuestLodger()`). Leave clear extension points for slaves, animals, toggles, bed and skip radius (US3), plus the auto-only skip radius check now: skip pawns within data-model.md `RescueStatueExtension.autoSkipRadius` cells of the footprint when `manual == false` (FR-009).
- [x] T017 [US1] In `Source/RescueUtility.cs`, add `TryFindLandingCell(Building_RescueStatue s, out IntVec3 cell)` per research R7: random in-bounds, standable, unfogged, pawn-free cell from `GenAdj.CellsAdjacent8Way(s)`; else the nearest such cell from `GenRadial.RadialCellsAround` (radius ~30) that is reachable from a cell next to the statue; else false.
- [x] T018 [US1] In `Source/RescueUtility.cs`, add `DoRescue(Building_RescueStatue s, Pawn p)` per research R7 and R12: find the landing cell (false → return false, nothing else happens), `pather?.StopDead()`, set `Position`, `Notify_Teleported(true, true)`, flash (`FleckMaker.Static` ExplosionFlash + `ThrowLightningGlow`) and one Core sound at the landing cell, `Messages.Message("RescueStatue_Rescued".Translate(p.LabelShort), new LookTargets(p), MessageTypeDefOf.PositiveEvent)`. No letter, no hediff calls. Returns true only when the pawn moved.
- [x] T019 [US1] In `Source/RescueUtility.cs`, add `CollectAutoTargets(Building_RescueStatue s, List<Pawn> into)`: from `s.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer)`, eligible with `manual: false` and close to death, sorted by `SummaryHealthPercent` ascending then `thingIDNumber` (research R6). Prisoners are not in the player faction list, which is fine: they are never eligible.
- [x] T020 [US1] In `Source/Building_RescueStatue.cs`, add the charge spend `TrySpendChargeFor(Pawn p)` (calls `DoRescue`; on success `charges -= 1`, and if it was at max `rechargeTicks = 0`) per data-model.md "State transitions: Charges" and FR-017, and public `DoAutoCheck()`: does nothing unless `Spawned`, `mode == Auto` and `charges > 0`; fills a reused static `List<Pawn>` with `CollectAutoTargets` and rescues in order while charges remain.
- [x] T021 [US1] In `Source/Building_RescueStatue.cs`, override `TickRare()`: call `base.TickRare()`, then `DoAutoCheck()` (recharge is added in US5, upgrades backstop in US6).
- [x] T022 [US1] Create `Pickle/Steps/RescueSteps.cs` with the custom steps the QA Analyst's report lists for US1 (contracts/test-hooks.md, "What the steps do themselves"): spawn a statue at a cell, down a colonist at N cells with health at X%, add bleeding so the pawn bleeds out in under 2 hours, record and compare the hediff list (def, part, severity), downed state and equipment, call `DoAutoCheck()`, assert the pawn touches the footprint, assert charges, assert a message naming the pawn was posted. Also create the ground-setup code (fresh test map, clear area, park starting colonists drafted, remove colony animals); since the owner's 21:11 decision this is the master-save build routine in `Pickle/Steps/MasterBuild.cs` (qa-report.md, "Master test save"), and reset message recording per scenario in the statue step. Every scenario's Background needs these, so they come first.
- [x] T023 [US1] Build both projects; the test-engineer runs the US1 scenarios (US1-1 to US1-7). Record results in this file.
  - Run 2026-12-18 22:40 (`-Filter "Rescue Statue"`): passed US1-1 "exactly 10%", both US1-2, US1-7. Failed in setup, before the statue acts (test bug, back to qa-analyst): US1-1 (×2), US1-3, US1-4, US1-5, US1-6 and the US1 Edge scenarios, because `TestPawns.BringHealthTo` can't get a pawn below about 8.3% health (window too narrow; it also logs "Tried to add health diff to missing part" from `TryRemoveLimb`). "Edge - every rescue lands on a standable cell" fails the master-map check (grass in a test-area cell on load). Still open.
  - Run 2026-12-18 22:58 (`-Filter "@us1"`, after the helper fix in 43a7e62; loads-cleanly run separately, 6/6 passed): same 4 passed, 14 failed. All 14 fail in setup with the same helper message (reached 8.27% / 8.30% / 8.65%, targets 8% and 5%); the grass check no longer fails. Test-engineer diagnosis: test bug. The helper's injury budget (0.97 × lethal threshold) runs out with every limb already removed and every non-vital part at 1.5 HP; the untouched vital parts (head, neck and so on) are the ~8.3% left. It also removes child parts one by one after rejecting the whole-limb removal, so each finger gets its own MissingBodyPart. No errors or warnings involving Rescue Statue in Player.log. Second fix attempt goes to qa-analyst. Still open.
  - Owner decision 2026-12-18 23:13: "below 10%" means any value under 10%, no exact targets; comparisons use relative health (commit 5320cdf). Run 2026-12-18 23:30: 16/18 passed; 2 test bugs (carry step didn't despawn the pawn first; a US1 scenario used a colony animal, which is US3).
  - Run 2026-12-19 01:24 (`-Filter "@us1"`, after commit 3a99ae9: carry step despawns first; the landing scenario uses two colonists and animal landing moved to a new @us3 scenario): **18/18 passed** (report `2026-12-19_012432`). loads-cleanly 6/6 passed (report `2026-12-19_012555`). Done.

**Checkpoint**: User Story 1 works on its own: an MVP statue that saves colonists in auto mode.

---

## Phase 4: User Story 2 - Picking who to rescue by hand (Priority: P1)

**Goal**: a mode toggle, and in manual mode a targeting gizmo that rescues any eligible pawn at any health.

**Independent Test**: quickstart.md rows US2-1 to US2-6.

### Implementation for User Story 2

- [x] T024 [US2] In `Source/Building_RescueStatue.cs`, add public `TryRescueManual(Pawn p)` (contracts/test-hooks.md): false unless `mode == Manual`, `charges > 0` and `RescueUtility.IsEligible(p, this, manual: true)`; then `TrySpendChargeFor(p)`.
- [x] T025 [US2] In `Source/Building_RescueStatue.cs`, override `GetGizmos()` (after `base.GetGizmos()`, only for a spawned player-faction statue) with gizmo 1 **Mode** (`Command_Action`, icon ModeAuto/ModeManual, label/desc from Keyed, flips `mode`) and gizmo 2 **Rescue** (`Command_Target`, shown only in Manual, targeting parameters and validator exactly as contracts/gizmos-and-text.md "Rescue targeting", action calls `TryRescueManual`; disabled with `RescueStatue_NoCharges` and `TicksToNextCharge.ToStringTicksToPeriod()` when `charges == 0`). Add a dev-mode-only gizmo that calls `DebugSetCharges` (refill / empty).
- [x] T026 [US2] Create `Pickle/Steps/ManualSteps.cs` with the custom steps the QA Analyst lists for US2: switch mode, call `TryRescueManual`, find the gizmos of a statue and assert whether a `Command_Target` is present, read its disabled reason, invoke the Mode gizmo's action.
- [x] T027 [US2] Build both projects; the test-engineer runs the US2 scenarios. Record results.
  - Run 2026-12-19 01:29 (`-Filter "@us2"`, commit e63073b): **9/9 passed**. loads-cleanly 5/6: the startup log had a Rescue Statue warning ("Building_RescueStatue probably needs a StaticConstructorOnStartup attribute", static gizmo Texture2D fields). Code bug, cause stated in the warning itself, so it went straight to the developer: icons moved to a `[StaticConstructorOnStartup]` class `RescueStatueTex` (commit be5744f).
  - Rerun 2026-12-19 01:32 after be5744f: loads-cleanly **6/6** (report `2026-12-19_013209`), US2 **9/9** (`2026-12-19_013224`), US1 regression **18/18** (`2026-12-19_013312`; eligibility code changed this phase). Done.
  - Note: the phase also pulled forward two pieces US2's scenarios need: T039 inspect lines 1-4 (US2-5 reads "Mode: Auto"; T039 stays open until US5 checks it) and the slave/colony-animal kinds of T034 (US2-1 rescues both by hand; auto mode respects the toggles; bed rule T033 and toggle gizmos T035 still open).

**Checkpoint**: User Stories 1 and 2 both work.

---

## Phase 5: User Story 4 - Building the statue (Priority: P1)

**Goal**: made at the sculptor's table (no research, Artistic 7, 500 stone + 500 silver + 50 jade), one per map, starting full, Auto, toggles on, brown.

**Independent Test**: quickstart.md rows US4-1 to US4-5.

### Implementation for User Story 4

- [x] T028 [US4] Verify the generated recipe in `Defs/ThingDefs_Buildings/RescueStatue.xml`: recipe users include TableSculpting, no research prerequisite, Artistic 7, cost 500 Stony stuff + Silver 500 + Jade 50; and that Metallic/Woody stuff is not allowed (defs-contract rule on `stuffCategories Inherit="False"`). Fix the XML if needed.
- [x] T029 [US4] Fill in `Source/PlaceWorker_OnePerMap.cs` per research R11: `AllowsPlacing` refuses when the map already has a `RescueStatue` or a `Blueprint_Install` of one, other than `thingToIgnore`; returns `"RescueStatue_OnePerMap".Translate()`. Moving the same statue on its map is allowed.
- [x] T030 [US4] Confirm `Building_RescueStatue.SpawnSetup` (T011) gives a brand-new statue Charges 2, Stage 0, Auto, both toggles on, and that a reinstalled statue keeps its state (the `initialized` flag in data-model.md `Building_RescueStatue.initialized`).
- [x] T031 [US4] Create `Pickle/Steps/BuildSteps.cs` with the custom steps the QA Analyst lists for US4: find the recipe for RescueStatue and assert users, research, skill and cost; call `PawnSatisfiesSkillRequirements` for a pawn with Artistic set to 6 and 7; call `PlaceWorker_OnePerMap.AllowsPlacing` with a statue, an install blueprint, and the same statue as `thingToIgnore`.
- [x] T032 [US4] Build both projects; the test-engineer runs the US4 scenarios. Record results.
  - Run 2026-12-19 01:37 (`-Filter "@us4"`, commit 97459f9): **10/10 passed** (report `2026-12-19_013731`), covering US4-1, US4-2, US4-3 (new statue, packed-up statue, install blueprint, moving the one statue) and US4-5. loads-cleanly **6/6** (`2026-12-19_013814`). US4-4 (a second map allows placement) is manual check M5.
  - Note: T029 also refuses placement while a build blueprint or construction frame of the statue exists on the map (not listed in R11, same one-per-map rule).

**Checkpoint**: Stories 1, 2 and 4 together are the minimum product.

---

## Phase 6: User Story 3 - Who can and can't be saved, and the toggles (Priority: P2)

**Goal**: slaves (Ideology) and colony animals are eligible; toggles stop auto mode from rescuing them; prisoners, guests, enemies, wild animals and corpses never; auto mode skips pawns on anything that counts as a bed.

**Independent Test**: quickstart.md rows US3-1 to US3-9 and the "carried pawn" edge case.

### Implementation for User Story 3

- [x] T033 [US3] In `Source/RescueUtility.cs`, add `IsInBed(Pawn p)` per research R5: `RestUtility.CurrentBed(p) != null` or any `Building_Bed` among the things on `p.Position` (covers beds, hospital beds, sleeping spots, animal beds and animal sleeping spots).
- [x] T034 [US3] In `Source/RescueUtility.cs`, complete `IsEligible` per research R4: slave check first (`ModsConfig.IdeologyActive && p.IsSlaveOfColony`), then free colonist, then colony animal (`RaceProps.Animal && Faction == Faction.OfPlayer`); everything else false (colony mechs and mutants are out, R4 literal reading). Auto mode only (`manual == false`): skip slaves when `RescueSlaves` is off, animals when `RescueAnimals` is off, and pawns where `IsInBed` is true. Colonists can't be toggled off (FR-008).
- [x] T035 [US3] In `Source/Building_RescueStatue.cs`, add gizmo 3 **Rescue slaves** (`Command_Toggle`, shown only when `ModsConfig.IdeologyActive`) and gizmo 4 **Rescue animals** (`Command_Toggle`, always), with "Auto mode only" in their descriptions (contracts/gizmos-and-text.md).
- [x] T036 [US3] Create `Pickle/Steps/EligibilitySteps.cs` with the custom steps the QA Analyst lists for US3: spawn and down a slave (Ideology must be active; otherwise `ctx.Require` fails it as a setup error), a colony animal, a prisoner, a guest, an enemy, a wild animal; put a pawn on a sleeping spot / animal bed; set toggles; have one pawn carry another (`carryTracker.TryStartCarry`) and assert not eligible; assert whether the slave toggle gizmo is present.
- [x] T037 [US3] Build both projects; the test-engineer runs the US3 scenarios (Ideology is always on in the studio run; US3-8 is `@wip`, manual check M11). Record results.
  - Run 2026-12-19 01:40 (`-Filter "@us3"`, commit 63b632e): 13 passed, 1 failed, 1 skipped (US3-8 `@wip`). Failure: US3-9 auto mode, in test setup. The "lies in a Bed" step required `RestUtility.CurrentBed != null` after only setting the posture, so the scenario stopped before the statue ran. Test-engineer: test bug (reproduced on a single-scenario rerun). QA Analyst changed the step's guard to the R5 definition (`CurrentBed` or a `Building_Bed` on the pawn's cell); no assertion changed.
  - Rerun 2026-12-19 01:43 after the fix: US3 **14/14 passed**, 1 skipped `@wip` (report `2026-12-19_014332`). loads-cleanly **6/6** (`2026-12-19_014436`), US1 regression **18/18** (`2026-12-19_014451`), US2 regression **9/9** (`2026-12-19_014600`). Done.
  - Note: mechs and mutants are now refused explicitly in both modes (R4 literal reading). The toggles' "Auto mode only" text was already in Keyed.

**Checkpoint**: eligibility matches FR-004 to FR-009 in both modes.

---

## Phase 7: User Story 5 - Charges and recharging (Priority: P2)

**Goal**: charges return one at a time per cooldown while below max; the inspect panel shows charges and time to the next one; everything survives save/load and minifying.

**Independent Test**: quickstart.md rows US5-1 to US5-5 and the "minified" edge case.

### Implementation for User Story 5

- [x] T038 [US5] In `Source/Building_RescueStatue.cs` `TickRare()`, add the recharge step before the auto check, per data-model.md "State transitions: Charges" and research R3: below max, `rechargeTicks += 250`; at or over `CooldownTicks`, subtract it and add one charge (at most one per tick); at max, `rechargeTicks = 0`. Uses data-model.md `RescueStatueStage.cooldownDays` via `CooldownTicks`.
- [x] T039 [US5] In `Source/Building_RescueStatue.cs`, override `GetInspectString()`: base string, then lines 1–4 of contracts/gizmos-and-text.md "Inspect string" (stage, charges, next charge or recharge time, mode). Line 5 (upgrade needs) comes in T047.
- [x] T040 [US5] Check the save/load and minify paths in `Source/Building_RescueStatue.cs`: all fields in `ExposeData` (T011) round-trip, the minified statue doesn't tick, and reinstalling keeps state (FR-025). Fix anything missing.
- [x] T041 [US5] Create `Pickle/Steps/ChargeSteps.cs` with the custom steps the QA Analyst lists for US5: advance N ticks on a statue by calling `TickRare` N/250 times on the main thread, assert `Charges`, `MaxCharges`, `CooldownTicks`, `RechargeTicks`, read the inspect string, set a full test state (charges, recharge progress, mode, toggles), minify and reinstall the statue. Save and reload use the `I save and reload the game` step in `MasterSaveSteps.cs` (already built: saves to its own new file, never over the master).
- [x] T042 [US5] Build both projects; the test-engineer runs the US5 scenarios. Record results.
  - Run 2026-12-19 01:49-01:53 (commit 8034055), one scenario per run: US5-1, US5-2, US5-3, US5-4 **4/4 passed** (reports `2026-12-19_014937`, `_015002`, `_015027`, `_015051`). loads-cleanly **6/6** (`_014921`). Regression after the inspect-string change: US1 **18/18** (`_015121`), US2 **9/9** (`_015230`).
  - Not run yet, by design: US5-5 (save/load incl. the upgrade in progress) and the packed-up edge case use the upgrade steps (`the statue has been upgraded to`, `is delivered to the statue`, the Upgrade button), which come with US6 (T047, T049). Run them with the US6 scenarios in T050.
  - T040 found nothing to fix: `ExposeData` covers every field, a packed-up statue isn't spawned so it doesn't tick, and `initialized` is saved so reinstalling keeps state. T039 now joins inspect lines with `\n` (no `\r\n`, no trailing blank line).

**Checkpoint**: the charge limit and its display work; state is save-safe.

---

## Phase 8: User Story 6 - Upgrading the statue (Priority: P2)

**Goal**: three upgrades in order (silver 500, gold 200, jade 200), materials hauled by colonists, each adding a max charge and one charge now, shortening the cooldown with carry-over, and changing the look; cancel drops what was delivered; deconstruct refunds installed upgrades.

**Independent Test**: quickstart.md rows US6-1 to US6-7, "Haul upgrade materials" and "Edge: deconstruct refund".

### Implementation for User Story 6

- [x] T043 [US6] In `Source/Building_RescueStatue.cs`, implement `IThingHolder` (`GetDirectlyHeldThings` → `innerContainer`, `GetChildHolders`) and the public `OrderUpgrade()` (only when `pendingStage == -1` and `stage` < last; sets `pendingStage = stage + 1`), `CancelUpgrade()` (`innerContainer.TryDropAll(Position, Map, ThingPlaceMode.Near)`, `pendingStage = -1`) and `StillNeeded(ThingDef def)` (pending stage cost minus what's held), per data-model.md "State transitions: Upgrade" and data-model.md `RescueStatueStage.upgradeCost`.
- [x] T044 [US6] In `Source/Building_RescueStatue.cs`, add `TryInstallUpgrade()`: when every cost line is fully held, destroy the held materials, `stage = pendingStage`, `pendingStage = -1`, `charges = min(charges + 1, MaxCharges)`, keep `rechargeTicks` (set to 0 if now at max), `DirtyMapMesh(Map)`, post `RescueStatue_UpgradeInstalled` (PositiveEvent, LookTargets = statue). Call it from `INotifyHauledTo.Notify_HauledTo` and as a backstop in `TickRare()` (FR-022, FR-023).
- [x] T045 [US6] In `Source/Building_RescueStatue.cs`, override `Graphic` per research R8: one `Graphic_Single` per stage from data-model.md `RescueStatueStage.texPath`, `ShaderDatabase.Cutout`, `def.graphicData.drawSize`, `Color.white`, built lazily and cached (FR-024).
- [x] T046 [US6] Create `Source/WorkGiver_HaulToRescueStatue.cs` (`WorkGiver_Scanner`) per research R9: `PotentialWorkThingsGlobal` = statues on the map with an upgrade pending; `HasJobOnThing` checks not forbidden, not burning, reservable, and something still needed (minus amounts already en route where 1.7 supports it); `JobOnThing` finds the closest reachable unforbidden stack with `GenClosest.ClosestThingReachable` and returns `JobMaker.MakeJob(JobDefOf.HaulToContainer, stack, statue)` with `count = min(stillNeeded, stack.stackCount)`. Create `Defs/WorkGiverDefs/RescueStatue_WorkGivers.xml` with WorkGiverDef `RescueStatue_HaulUpgradeMaterials` exactly as contracts/defs-contract.md. If vanilla `JobDriver_HaulToContainer` won't take the statue in 1.7, use the R9 fallback (`JobDriver_HaulToRescueStatue` + JobDef `RescueStatue_HaulToStatue`) and say so in the phase report.
- [x] T047 [US6] In `Source/Building_RescueStatue.cs`, add gizmo 5 **Upgrade** (label/desc name the next stage and its cost) and gizmo 6 **Cancel upgrade**, as contracts/gizmos-and-text.md, and inspect line 5 `RescueStatue_Inspect_UpgradeNeeds`.
- [x] T048 [US6] In `Source/Building_RescueStatue.cs`, override `Destroy(DestroyMode mode)` (or `DeSpawn`, whichever runs before the map is lost) per data-model.md "Destroy / deconstruct": always drop `innerContainer` near the statue; on `DestroyMode.Deconstruct` also drop, for each installed stage 1..stage, `GenMath.RoundRandom(count × def.resourcesFractionWhenDeconstructed)` of its material. Don't drop on minify (`DestroyMode` / despawn for minifying keeps the container inside the statue).
- [x] T049 [US6] Create `Pickle/Steps/UpgradeSteps.cs` with the custom steps the QA Analyst lists for US6: order/cancel an upgrade, put N of a material straight into the statue's container and trigger the install, assert `StillNeeded`, read the Upgrade gizmo's label, count a material on the ground next to the statue, deconstruct the statue, spawn a material stack in a stockpile and run ticks until a hauler finishes (generous tick limit).
- [x] T050 [US6] Build both projects; the test-engineer runs the US6 scenarios, plus US5-5 and the packed-up edge case (held back from T042 because they need the upgrade steps). Record results.
  - 2026-12-19: vanilla `HaulToContainer` takes the statue (no R9 fallback needed). First US6 run 13/14: US6-5 failed because the info line printed "Still needs" (capital S, added by the formatted Translate overload); fixed in code (05666ec) so it prints the contract's lowercase text. Packed-up edge failed twice: (1) code bug, a packed-up statue still got rare ticks and recharged (dc7bf81: `TickRare` does nothing while unspawned); (2) test bug, Ana healed from just under 10% to 10.1% during the pause, so the scenario now lowers her below 10% again after reinstalling (043b809, QA Analyst confirmed against FR-007, nothing it checks was weakened).
  - Final: US6 14/14 (incl. defs FR-018, FR-021, hauling def, real hauling scenario, both refund edges), US5 7/7 (incl. US5-5 and the packed-up edge), loads-cleanly 6/6 (now also checks the hauling def). Regression: US1 18/18, US2 9/9, US3 14/14 (+1 skipped, US3-8 manual M11), US4 10/10.

**Checkpoint**: all user stories work on their own and together.

---

## Phase 9: Polish & Cross-Cutting Concerns

**Purpose**: edge cases across stories, art, docs, final clean run.

- [x] T051 (done: every phrase the @edge scenarios use was already bound in RescueSteps, ManualSteps, ChargeSteps and UpgradeSteps, so no new step class was needed; no mod bug found) [P] Steps for the remaining edge cases in `Pickle/Steps/EdgeSteps.cs` as the QA Analyst lists them: pawns on every cell touching the footprint (pawn lands on the nearest free cell that can be walked to), walls on every touching cell but one (pawn lands in the gap), walls on every touching cell (fully enclosed: no rescue and no charge spent), pawn already within 2 cells, corpse.
- [ ] T052 (DEFERRED. Placeholders kept: final art waits for the owner's decision on the customer's look change (2026-12-18)) [P] Replace the placeholder textures from T013 with finished original art for the four stages (brown tree; silver tree; silver with gold lines; silver with gold lines and green swirls) and the seven gizmo icons, if the developer can produce them; otherwise keep the placeholders and list "final art" as an open item in the phase report for the owner. No assets from the game or other mods.
- [x] T053 [P] Update `README.md` with what the mod does, requirements (RimWorld 1.7, Harmony; Ideology optional) and the build command from quickstart.md.
- [x] T054 (result 2026-12-19, run 2026-12-19_023858: 78 scenarios, 77 passed, 0 failed, 1 skipped as designed (US3-8 needs a game without Ideology: manual check M11); the "no errors or warnings" check passed) Run the full suite (quickstart.md, "Run the tests") in the studio run (Ideology on; without Ideology is manual M11/M12): every scenario in `loads-cleanly.feature` and `rescue-statue.feature` passes with 0 console errors and warnings (SC-001). Record results here.
- [x] T055 (result 2026-12-19: Assemblies/RescueStatue.dll has no Pickle or test-class reference; Patches/ holds only .gitkeep; Source keeps only the public hooks plan.md allows, DoAutoCheck and DebugSetCharges) Check the shipped DLL has no reference to Pickle and no test-only code (plan.md, Structure Decision), and that `Patches/` is still empty.

---

## Phase 10: Second playtest build (playtest feedback and change requests C1-C4, branch playtest/build-2, PR #7)

**Purpose**: the customer's first playtest feedback plus change requests C1-C4 (idea changes.md, approved by the owner 2026-12-19). See spec Clarifications "Playtest 1 bug" and "Change request C2" to "Change request C4".

- [x] T056 Auto check robust against other mods: statue work before `base.TickRare()`, per-pawn guard, 7 `@real-ticks` regression scenarios (commit 4439c49).
- [x] T057 [C2] Adjustable auto threshold (FR-027, FR-007, FR-025): in `Defs/ThingDefs_Buildings/RescueStatue.xml` the extension's `healthThreshold` becomes the default `0.25`, plus new `autoThresholdMin` `0.05` and `autoThresholdMax` `0.50` (`RescueStatueExtension.cs`, with ConfigErrors checks: 0 < min <= default <= max <= 1). `Building_RescueStatue` saves its own `autoThreshold` (Scribe default: unset → the def default; repaired into min..max on load), exposes a public clamped `AutoThreshold` property for tests, and `RescueUtility` reads the statue's value instead of the def's. Gizmo, auto mode only, after the mode toggle: `Command_Action` with a gauge icon (`Textures/UI/Commands/RescueStatue/AutoThreshold.png`, placeholder for now, final icon by the artist), label "Auto rescue below: {0}", opening the vanilla `Dialog_Slider` (whole percent 5..50, Cancel / OK). Keyed text in `Languages/English/Keyed/RescueStatue.xml`; also update `RescueStatue_Command_ModeDesc`, which still says 10%. Kept on minify (FR-025).
- [x] T058 [C2] Pickle steps the QA Analyst lists for C2 (set / read the threshold, read the gauge gizmo's label, whether it's shown). Run the C2 scenarios, the US1 scenarios that moved from 10% to 25%, `@real-ticks` and `loads-cleanly`. Record results. **2026-12-19:** `@c2` 24/24, `@us1` 38/38, `@real-ticks` 9/9, `loads-cleanly` 6/6 passed. The first `@c2` run skipped the window scenario because the game's copy of the feature file was older than the last build. After a rebuild, it passed.
- [x] T059 [C3] Upgrade work (FR-028, FR-022, FR-025; spec Clarifications "Change request C3"). In `RescueStatueExtension.cs` each `RescueStatueStage` gets `upgradeWork` (raw work, like vanilla `WorkToBuild`; ConfigErrors: stages above 0 need > 0); in `Defs/ThingDefs_Buildings/RescueStatue.xml` silver `9000`, gold `18000`, jade `27000` (shown in game as 150 / 300 / 450). `Building_RescueStatue`: saved `upgradeWorkDone` (Scribe default 0); `TryInstallUpgrade` (from `Notify_HauledTo` and `TickRare`) installs only when every material is delivered **and** `upgradeWorkDone >= upgradeWork`; public `MaterialsDelivered`, `UpgradeWorkLeft`, `DoUpgradeWork(float amount)` (adds work, installs when done); `CancelUpgrade` resets the work; installing resets it. Materials are used up only at install, as now. Inspect line while the work is pending, e.g. "Silver upgrade: 40% of the work done" (Keyed). Dev-mode gizmo "DEV: finish upgrade work". New `WorkGiver_DoRescueStatueUpgradeWork` (`workType` Construction, Manipulation required, statue spawned, same faction, not forbidden/burning, reservable, materials delivered, work left) and `JobDriver_DoRescueStatueUpgradeWork` (`JobDef` in `Defs/JobDefs/`; go to touch, then a work toil that each tick adds the pawn's `ConstructionSpeed` at the same rate as vanilla `JobDriver_ConstructFinishFrame`, gives Construction XP like it, shows a progress bar, ends when the upgrade is installed or the statue is gone / cancelled). Work is kept through interruption, save/load and minify. Old saves: `upgradeWorkDone` starts at 0. Pickle steps the QA Analyst lists. **2026-12-19 (commit da707d4):** `@c3` 34/35 on the first run. The one failure was a test bug: the old-save scenario did work with only 200 of 500 silver delivered, which FR-028 forbids. The QA Analyst fixed its setup (deliver all 500, then 20 work). After a rebuild: `@us6` 44/44 (includes every `@c3` upgrade scenario), `@real-ticks` 14/14, `loads-cleanly` 6/6 passed; the three `@c3` def checks passed in the first run. The work rate (Construction Speed × 1.7 per tick) and XP (0.25 per tick) are vanilla's from memory, not checked against decompiled source: for the code review.
- [x] T060 [C4] Not sellable, not stocked by traders (FR-029, US4 scenarios 6-7; spec Clarifications "Change request C4"). In `Defs/ThingDefs_Buildings/RescueStatue.xml` add `<tradeability>None</tradeability>` (keep the empty `tradeTags` and `thingSetMakerTags`); update `contracts/defs-contract.md` to match. Check against the game's code (not from memory) that the packed-up statue (a `MinifiedThing` holding it) is also refused: the player's sellable check must look at the inner thing. If it doesn't, add the smallest fix (e.g. a Harmony postfix on the sellable check for a minified statue). No C# expected otherwise. Pickle steps the QA Analyst lists. Run `@c4`, `@us4` and `loads-cleanly`; record results here. **2026-12-19 (commits 86ef1e5, 54b933f, 743bdc8, 8852130):** the decompiler was not allowed in this unattended run, so the game's code was not read. The packed-up scenarios checked the minified case in game instead: the def change alone refuses it, so no Harmony fix was needed. First `@us4` run: 21/22. The deterministic "no trader kind will trade or stock it" check failed with a bare exception. Diagnosis: vanilla `StockGenerator_Tomes.HandlesThingDef` throws a NullReferenceException with no game loaded, for every def (SculptureLarge, Wall, Silver and Steel too), so the cause was not our def. The QA Analyst confirmed that failing on any exception went beyond FR-029. A generator that throws for the statue and for a SculptureLarge control is now recorded as "not checkable without a game" (7 Tomes generators). The live 20× stock-generation scenario covers those in a real game: 10,020 generator runs, none threw, never a statue. A throw only for the statue, or any true result, still fails. After that: `@us4` 22/22 (includes all 12 `@c4`) and `loads-cleanly` 6/6 passed. Still for the code review: the C3 work rate and XP were not checked against vanilla, for the same decompiler reason.
- [ ] T061 [C1] Charge wisps (one per ready charge at the 5 branch tips) - wisps part DONE [x]; new gizmo icons still open, waiting for her round 3 verdict. Art round 4 (2026-12-19 13:43): she likes the wisp look; the verdict "changes" is only the fill order, which she confirmed: 1 = top centre; 2 = upper left + upper right; 3 = top centre + upper left + upper right; 4 = upper left, upper right, far left, far right; 5 = all. This replaces the 13:13 default order. The wisp texture itself needs no new art.
- [ ] T062 Code and security review, the full suite, merge, playtest build. **2026-12-19:** review round 1 done and fixed (e966fee), re-review of e966fee clean. Full suite on playtest/build-2 (C1-C4): 163 scenarios, 162 passed, 0 failed, 1 skipped (US3-8, needs no Ideology, expected). Report: `E:/RimWorldDev/_pickle-reports/RescueStatue/2026-12-19_221319/`. Still to do: merge PR #7, progress update, second playtest build.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies.
- **Foundational (Phase 2)**: needs Setup. Blocks every story.
- **US1 (Phase 3)**: needs Foundational. Creates `RescueUtility` and the charge spend that US2, US3 and US5 build on.
- **US2 (Phase 4)**: needs US1 (`TrySpendChargeFor`, `IsEligible`, `DoRescue`).
- **US4 (Phase 5)**: needs Foundational only; can run before or alongside US1/US2 (different files apart from T030, which is a check).
- **US3 (Phase 6)**: needs US1 (`IsEligible`) and US2 (gizmo list).
- **US5 (Phase 7)**: needs US1 (`TickRare`, charge spend) and US2 (inspect/gizmo base).
- **US6 (Phase 8)**: needs US5 (recharge carry-over, inspect string) and US2 (gizmo list).
- **Polish (Phase 9)**: needs all stories.

### User Story Dependencies

- US1 → US2 → US3; US1 → US5 → US6; US4 independent after Foundational.
- Every story stays independently testable: each has its own Pickle scenarios and its own steps file.

### Within Each Story

- Mod code first, then the steps file for that story, then build and the test-engineer's run.
- `Source/Building_RescueStatue.cs` and `Source/RescueUtility.cs` are shared files, so tasks touching them within a phase run in order (no [P]).

### Parallel Opportunities

- Phase 1: T002, T003 alongside T001.
- Phase 2: T006, T007, T008, T010, T012, T013 in parallel; T009 after T007 and T010; T011 after T007; T056 after T004 and T009 (it reads the def and the extension's stage table).
- US4 (Phase 5) can run in parallel with US1/US2 if two developers are available.
- Phase 9: T051, T052, T053 in parallel.

---

## Parallel Example: Phase 2

```text
Task: "T006 RescueStatueMod.cs (Harmony instance, no patches)"
Task: "T007 RescueStatueExtension.cs (stage table + ConfigErrors)"
Task: "T012 Keyed strings in Languages/English/Keyed/RescueStatue.xml"
Task: "T013 Placeholder textures"
```

## Parallel Example: US4 alongside US1

```text
Developer A: T015–T023 (RescueUtility, auto check, RescueSteps.cs)
Developer B: T028–T032 (recipe check, PlaceWorker_OnePerMap, BuildSteps.cs)
```

---

## Implementation Strategy

### MVP First (User Story 1)

1. Phase 1 Setup, Phase 2 Foundational.
2. Phase 3 (US1): auto rescue of colonists.
3. Stop and validate: US1 scenarios pass.

### Incremental Delivery

1. Setup + Foundational → the def loads.
2. US1 → auto rescue (MVP).
3. US2 → manual mode.
4. US4 → craftable, one per map (minimum product complete).
5. US3 → slaves, animals, toggles, beds.
6. US5 → recharge and inspect panel.
7. US6 → upgrades, hauling, looks, refunds.
8. Polish → edge cases, art, full clean run.

The studio calls the developer **one phase at a time** (studio rules, step 6), with a checkpoint after each.

---

## Notes

- One master test save, built by the tests (owner decision 2026-12-18 21:11): defined in code (`MasterMap`), built once into `Pickle/Fixtures/rescue-statue-base.rws` with a fingerprint stamp, loaded by every scenario, never saved over, rebuilt only when the fingerprint or mod list changes or it fails to load cleanly (qa-report.md, "Fixture: one master test save, built by the tests"). Nothing for the owner to make by hand. If building it can't work, see the fallback there; that is a `waiting-owner` stop.
- Never weaken a test to make it pass; report a test that looks wrong to the Lead Developer.
- Never change the approved numbers; they are in the XML only.
