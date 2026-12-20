# QA report: Rescue Statue tests (step 5, tests first)

Written by the QA Analyst before any code. Test files:

- `Pickle/Features/rescue-statue.feature`: behaviour tests. One master test save (owner decision 2026-12-18 21:11, see "Fixture" below): each scenario's Background makes sure `Pickle/Fixtures/rescue-statue-base.rws` is up to date (built by the test code when needed), loads it with Pickle's stock fixture step, checks it still matches the definition, and places the statue at (100, 100). Tags: `@us1`–`@us6`, `@edge`, `@ideology`, `@no-ideology`, `@wip`, `@slow`, `@master-save` (was `@generated-map`). "N cells east of the statue" means cell (101+N, 100): 1 cell east touches the statue, 2 is inside the area auto mode skips, 3 is just outside it.
- `Pickle/Features/rescue-statue-defs.feature`: no save needed (`@no-fixture`). Bill, cost, allowed stone, Artistic 7, 2×2 size, stage table (4 stages, charges, cooldowns, upgrade costs), and the US6 hauling job's def `RescueStatue_HaulUpgradeMaterials` (scenario "US6 - the upgrade hauling job exists as a def", `@us6`, runs from T050).
- `Pickle/Features/loads-cleanly.feature`: loads after Harmony; `RescueStatue`, `Make_RescueStatue` exist; the 4 stage textures and every text key exist; no errors, and no warnings involving Rescue Statue, at startup (vanilla and DLC warnings listed, not failed). It checks only what exists after the foundation phase (changed 2026-12-18 after the first test run: the hauling def check moved to the defs file, not dropped). Once T046 is built, the QA Analyst adds the hauling def back to loads-cleanly too.

- Change 2026-12-19 (T050 test fix): in the packed-up edge scenario Ana healed from below 10% to 10.1% during the 2500-tick pause, so the reinstalled statue correctly skipped her (spec FR-007); the scenario now lowers her below 10% again (`the health of "Ana" drops below 10%`) just before the auto check. She is still below 10% during the pause, so "rescues nobody while packed up" is still proven. Risk: that step fails setup if she happens to still be under 10% after the pause.

## Coverage

| Spec | Test scenario(s) |
|---|---|
| US1-1 | "US1-1 - auto mode moves a colonist…", "US1-1 - the rescue happens within 5 seconds…" (real ticks), "US1-1 - exactly 10% health counts…" |
| US1-2 | "US1-2 - … left alone, then rescued…", "US1-2 - … bleeding slowly is not rescued" |
| US1-3 | "US1-3 - a rescue posts a positive message…, and no letter"; flash and sound manual (M1) |
| US1-4 | "US1-4 - a rescue never heals…" |
| US1-5 | "US1-5 - with no charges nothing happens…" |
| US1-6 | "US1-6 - … lowest health is rescued first" |
| US1-7 | "US1-7 - … will bleed to death within 2 hours is rescued" |
| US2-1 | "US2-1 - manual mode rescues a downed colonist and a colony animal…", "US2-1 - … a downed slave…" (@ideology) |
| US2-2 | "US2-2 - manual mode never rescues anyone by itself" |
| US2-3 | "US2-3 - with no charges the Rescue button is disabled…"; tooltip wording manual (M2) |
| US2-4 | "US2-4 - pawns that aren't eligible can't be picked…" |
| US2-5 | "US2-5 - the mode button switches…"; icon manual (M3) |
| US2-6 | "US2-6 - in auto mode the Rescue button is not shown…" |
| US3-1 to US3-9 | one or more "US3-n - …" scenarios each (slave ones tagged @ideology, which always run). US3-8 is kept as a `@wip` scenario and checked by hand (M11): the test run always has Ideology on |
| US4-1, US4-2 | defs file, plus "US4-2 - … Artistic 6 can't…; Artistic 7 can"; a colonist actually taking the bill is manual (M4) |
| US4-3 | four "US4-3" scenarios: new, stored, waiting to be installed, moving the same statue (allowed) |
| US4-4 | manual (M5) |
| US4-5 | "US4-5 - a newly finished statue…" (texture path); the art is manual (M6) |
| US5-1 to US5-5 | one "US5-n" scenario each (US5-5 = save and reload) |
| US6-1 to US6-7 | one "US6-n" scenario each, plus a real hauling scenario for US6-2 (@slow) and a second US6-7; defs file: 4 stages, upgrade costs (FR-021), hauling job def; looks manual (M7) |
| Edge cases | not rescued twice; 2-tile skip at 1/2/3 cells; manual within 2 tiles; touching cells taken by pawns; walls with one gap; fully walled in; carried pawn; dies before the check; packed up and reinstalled; packed up and reinstalled with an upgrade part-delivered (FR-025, added 2026-12-19); deconstruct refund; delivered materials dropped when destroyed; always lands on a standable cell |
| Other map, added to an existing save | manual (M5, M10). Mental state not tested |
| SC-001 | loads-cleanly.feature (with Ideology); without Ideology manual (M12) |
| SC-009 | manual (M9) |

## Custom steps the developer must implement

Every step touches the game, so it runs inside `OnMain`. Pickle matches on the text only (Given/When/Then ignored), so set and check steps use different wording on purpose. The exact texts are in the feature files; this lists what each must do.

**Master test save (new, owner decision 2026-12-18 21:11; replaces the per-scenario map generation)**. Waiting is done by polling with `OnMain` between awaits, never by blocking the main thread. The Background is now exactly:

```
Given the master test save "rescue-statue-base" is up to date
And the save "rescue-statue-base" is loaded                      # Pickle stock step, not ours
And the loaded map matches the master test map definition
And a finished rescue statue stands at (100, 100)
```

*The definition.* One class in the steps project (e.g. `MasterMap`) holds every value the master is built from, and nothing else decides them: name `rescue-statue-base`; a `DefinitionVersion` int (bump it whenever the build code changes in a way the values don't show); world seed `20261218`; map 200×200; first flat or small-hills temperate-forest tile that allows a settlement; summer; the quick-test start (`Root_Play.SetupForQuickTestPlay`, Crashlanded); pen (10, 10)–(30, 30); test area (70, 80)–(170, 120) cleared to Concrete (fertility 0, so no plants grow back), unroofed, unfogged, empty; starting colonists drafted in the pen, one per cell; no colony animals; no non-player pawns; game paused. Its **fingerprint** is the SHA-256 of a canonical text of all those values (one `key=value` per line, fixed order, invariant culture). Game version and mod list are **not** in the fingerprint (they are handled by the load-cleanly rule). The build must actually use the definition's values: after generating, check the world's seed string equals the definition's seed (the first run found the game picked another seed, which the fingerprint can't notice because it hashes the definition, not the built map); a different seed is a setup error, and the seed actually used goes in the build summary and the stamp.

*The stamp.* Next to the save, `Pickle/Fixtures/rescue-statue-base.fingerprint.txt`, written **last** in a build (so a build that dies half-way leaves no valid stamp and is redone): the definition fingerprint, the definition's canonical text (readable), the SHA-256 of the `.rws` file as written, the game version (`VersionControl.CurrentVersionStringWithRev`), and the active mod package IDs in load order.

*Where the files go.* `<this mod's RootDir>/Pickle/Fixtures/`, found through `LoadedModManager` by package ID `daraynlb.rescuestatue` (the same folder Pickle's fixture step searches). Never the player's own save list.

Steps:

- `the master test save {string} is up to date` (step timeout about 600 s: it may build). The name must equal `MasterMap.Name`, otherwise a setup error. Decide whether to (re)build, in this order, and log the reason with `LogPrefix`:
  1. the `.rws` or the stamp is missing → build;
  2. the stamp's fingerprint ≠ the definition's → build;
  3. the `.rws` file's SHA-256 ≠ the stamp's → build, and log a **warning** "the master was changed after it was built (saved over?)": this is what makes the no-save-over rule visible;
  4. the stamp's game version or active mod list ≠ the current ones → build (a save from another game version or mod list opens with RimWorld's mismatch warning, so it can't load cleanly);
  5. once per test run (a static flag), even if 1–4 pass: trial-load the master (the same load Pickle uses), and check the load's log with `LogRule` (no error, and no warning involving Rescue Statue) and that the map matches the definition (same checks as the step below). If it fails → build, then trial-load again; a second failure is a setup error with the logged lines attached (`ctx.Attach`).

  **Log rule: ignore RimWorld's own warnings, fail on ours (owner decision 2026-12-18 21:50; replaces the earlier "one known vanilla warning" rule).** One shared helper, `LogRule` (`Pickle/Steps/LogRule.cs`), decides for every log check in the steps. The trial load (item 5 above), the master load (capture opened at the end of `the master test save {string} is up to date`, closed and checked in `the loaded map matches the master test map definition`), `I save and reload the game` (around its load), and loads-cleanly's `no warnings involving Rescue Statue were logged while the game started` all call it. None has its own list or exceptions.
  - *Input:* each captured line has its kind (error or warning), its text and its stack trace. Harmony-captured lines take the stack at capture time (`StackTraceUtility.ExtractStackTrace()` or `Environment.StackTrace`). The startup copy uses each `LogMessage`'s own stack trace. Plain messages (`Log.Message`) are not looked at.
  - *Errors always fail.* An error is any error-level line: `Log.Error`, `Log.ErrorOnce`, and exceptions or errors the game prints through Unity (`LogType.Error`, `Exception`, `Assert`). Each line counts once, even if it arrives by two routes. It doesn't matter which mod or DLC caused it.
  - *A warning fails only if it involves Rescue Statue,* meaning its text or its stack trace contains (ordinal, case-insensitive substring) any of these markers, built once after mods load:
    1. `RescueStatue`. This covers the mod's namespace and the test steps' namespace `RescueStatue.Steps` (warnings from our test code count: they are ours; this also catches the "[RescueStatue tests] " log prefix), the defNames `RescueStatue`, `Make_RescueStatue`, `RescueStatue_HaulUpgradeMaterials`, our text keys and texture paths;
    2. the package ID `daraynlb.rescuestatue`;
    3. the mod's folder name and its full `RootDir` path (checked with both `\` and `/`);
    4. the defName of every def whose `modContentPack` is this mod (found by package ID), so defs added later are covered without editing the list;
    5. the names of the assemblies this mod loads (its content pack's loaded assemblies);
    6. the mod's name `Rescue Statue`.
    No regex and no "ignore" list. A marker that wrongly matches a vanilla warning is reported to QA and the Lead Developer, never loosened quietly.
  - *Every other warning is ignored but kept visible.* The helper attaches every ignored warning to the report (`ctx.Attach("<where>-ignored-warnings", ...)`) with its count and text, even when the count is 0, so the report always shows the check ran.
  - *Outcome:* the helper returns the failing lines (errors plus our warnings). Each caller decides what kind of failure that is. Trial load: rebuild once, then a setup error with the lines attached, as before. Master load: setup error (`ctx.Require`). Save and reload, and startup: test failure (`ctx.Assert`). An ignored warning never causes a rebuild or a failure.
  - *No work to make vanilla warnings go away:* the build doesn't repair ideoligions or anything else so the save produces zero vanilla warnings (e.g. Ideology's "A hidden ritual precept was missing, adding: Funeral (no corpse)", logged once per ideoligion on load). They show up as ignored warnings in the report.
  - Our own deliberate warning "the master was changed after it was built (saved over?)" is logged in the up-to-date step, outside any capture window, and must stay there: inside a window it would count, because it's ours.
  - RimWorld's log keeps only its newest entries. If it is full when the startup copy is taken, say so as a warning in the report (an older warning about our mod could have been pushed out).
  
  *Build* = what the old ground-setup steps did, run in one go from code: go to the main menu, start the quick-test game with the definition's values, run until the drop pods have landed, remove non-player pawns, clear the pen, park the colonists drafted, remove colony animals, clear the test area, pause, close dialogs, then check the map matches the definition. Then save: `GameDataSaveLoader.SaveGame("RescueStatueTests-master-build")` (wait until the file exists and no long event is running), copy it to `rescue-statue-base.rws.tmp` in the fixtures folder, replace `rescue-statue-base.rws` with it, delete the copy in the save list, then write the stamp. Attach a short build summary (seed, tile, biome, colonists, ticks run) to the report. With Ideology active the colony must have a primary ideoligion (setup error otherwise).
  
  The existing code in `SetupSteps.cs` (`FreshTestMap`, `ClearArea`, `ParkColonists`, `NoColonyAnimals`) becomes the build routine; those four step texts are no longer used by any feature file and can be removed or kept as internal methods.

- `the save {string} is loaded`: **Pickle's stock step**, used as it is to load `Pickle/Fixtures/rescue-statue-base.rws`. It doesn't touch game state from the step thread, so it's safe (studio notes, rule 3). Nothing to implement.

- `the loaded map matches the master test map definition` (step timeout about 60 s). Runs after every load, because some of the build's settings are not kept in a save:
  1. pause and keep paused; clear `Find.Storyteller.storytellerComps` and the incident queue again (the storyteller rebuilds its comps from its def on load, so incidents come back otherwise); close dialogs (not RimWorks windows);
  2. check, as **setup errors** (`ctx.Require`), not test failures: map is 200×200; at least one free colonist, all of them drafted and inside the pen; no player animals; no non-player pawns; every cell of the test area standable, unroofed, unfogged, with no things on it; with Ideology active, a primary ideoligion. Report the first 10 bad cells.
  3. log `tick`, colonist count and "master test map ready".
  
  No "reset the area between scenarios" step is needed: every scenario reloads the master, so the area is clean at the start of each one.

- `the master test save {string} was not changed` (used in US5-5 after the save and reload, can be used anywhere): the `.rws` file's SHA-256 still equals the stamp's, and its last-write time hasn't changed since the Background. A difference is a test failure (`ctx.Assert`), naming the file.

- Changes to steps below:
  - `I save and reload the game` must **save to its own new file**, never to the master or anywhere in `Pickle/Fixtures/`: name `RescueStatueTests-<scenario line>-<UTC yyyyMMddHHmmss>` in the normal save list, refuse (setup error) any name equal to the master's or any path under the fixtures folder, load it back, then delete it. If Pickle's host `SaveAndReload` is used, check which file it writes to: if it writes over the save that was last loaded, don't use it (see risks).
  - The statue step still resets message recording and the letter count (each scenario is a new load).
  - `RequireMap`'s error now says "load the master test save first (Background)".

**Common**
- `a finished rescue statue stands at \({int}, {int}\)`: spawn `RescueStatue` (granite blocks, player faction, north, cells cleared); it is "the statue" for the scenario. Start recording messages (a Harmony postfix on `Messages.Message` inside the steps DLL is fine) and note the letter count.
- `the colony's standing colonists are drafted`: so nobody carries test pawns away during real-tick scenarios.
- `the statue runs its auto check`: `DoAutoCheck()`.
- `the statue is ticked for {int} ticks`: only the statue's `TickRare()`, N/250 times; N not a multiple of 250 is a setup error.
- `the game runs for {int} ticks`: real game ticks.
- `I save and reload the game`: save to a new file of its own (rules above, never the master), load it, delete it; afterwards look the statue (one per map) and each named pawn (by ID) up again.
- `Ideology is active` / `Ideology is not active`: setup error (`ctx.Require`) if wrong.

**Making pawns** (the steps keep the test name; it isn't set on the pawn)

Health wording changed on 2026-12-18 23:13 (owner decision, see "Health in tests" below). Types for all of these: `colonist`, `slave`, `colony-animal`, `prisoner`, `guest` (non-hostile visitor), `enemy`, `wild-animal`. Downed, alive.
- `a downed {word} {string} lies {int} cells east of the statue with {int}% health`: **only for 10% or more** (the scenarios use 10, 30, 40, 50, 60). Not bleeding. `SummaryHealthPercent` at most X% and no more than 1.5 points below. Something like anaesthetic may keep a high-health pawn downed.
- `a downed {word} {string} lies {int} cells east of the statue with health below 10%`: NEW. Any health strictly under 10%. Lower the pawn until `SummaryHealthPercent` < 0.10; no exact value. Suggested: aim just under the line (about 9.5%), which the helper reaches; the lowest it can reach (about 8.3%) is only needed for "lower than" chains. Fail (setup error) only if the pawn can't get under 10%.
- `a downed {word} {string} lies {int} cells east of the statue with health below 10%, lower than {string}`: NEW. Same, and the pawn's health must be clearly lower than the named pawn's (already placed): `<` the other's `SummaryHealthPercent` by at least 0.5 percentage points (0.005), and still < 10%. Setup error if the named pawn doesn't exist or the helper can't get the margin. Chains: a pawn may name a pawn that itself used "lower than". Because the floor is about 8.3%, the first pawn of a chain should land high under 10% (about 9.5 to 9.9%) so a 3-pawn chain still fits (about 9.7, 9.0, 8.4).
- `… with {int}% health and bleeding out in under 2 hours`: assert bleeding and `TicksUntilDeathDueToBloodLoss < 5000`. (Health stays above 10%: US1-7 uses 40%.)
- `… with {int}% health and bleeding slowly, more than 4 hours from death`: more than 10000 ticks left. (US1-2 uses 40%.)
- `… with health below 10%, bleeding and with blood loss`: CHANGED from `with {int}% health, bleeding and with blood loss` (only US1-4 used it, at 8%). Untreated bleeding wound plus `BloodLoss`, health under 10%.
- `a downed {word} {string} has collapsed on a {string} {int} cells east of the statue with health below 10%`: CHANGED from `… with {int}% health` (all uses were under 10%). Spawn that bed def (default material, ours); pawn lies on its cell, not in it.
- `a downed {word} {string} lies in a {string} {int} cells east of the statue with health below 10%`: CHANGED the same way. Pawn actually in the bed (`CurrentBed` not null).
- `a new colonist {string} stands {int} cells east of the statue`; `a new colonist {string} with Artistic {int} stands {int} cells east of the statue` (not incapable of Artistic).
- `the health of {string} drops below 10%` (NEW; the one use, US1-2, went from "drops to 9%"): lower the pawn to any value under 10%, setup error if it is already under 10% or can't get there. `the health of {string} drops to {int}%` may stay for targets of 10% or more but no scenario uses it now. `{string} dies` (corpse stays), `{string} picks up {string}`, `{string} puts {string} down`.
- `every cell touching the statue has a standing colony animal on it`, `walls fill every cell touching the statue`, `walls fill every cell touching the statue except \({int}, {int}\)`.

**Pawn checks**
- `{string} is next to the statue` (alive, spawned, on one of the 12 touching cells) / `{string} is not next to the statue`.
- `{string} has not moved`, `the corpse of {string} has not moved`, `{string} is at \({int}, {int}\)`.
- `{string} lies on a free standable cell next to the statue`; `{string} lies on a free standable cell 2 cells from the statue` (in bounds, standable, no other pawn, reachable).
- `{string} is still downed`, `{string} is still bleeding`.
- `I note the condition of {string}` / `the condition of {string} is unchanged`: every hediff (def, part, severity, bleed rate, tended), overall health, downed, every need level, equipment, apparel and inventory (def, count, hit points).

**Statue state**
- Set: `the statue's charges are set to {int}` (`DebugSetCharges`), `the statue is switched to {word} mode`, `the statue's {word} toggle is turned off` (slave or animal).
- Check: `the statue has {int} of {int} charges`, `the statue is in {word} mode`, `the statue's {word} toggle is {word}`, `the statue is at the {string} stage` (built, silver, gold, jade = 0–3), `the statue's cooldown is {int} ticks`, `the statue's recharge progress is {int} ticks`, `the statue is drawn with the {string} texture` (Graphic path ends with the name).
- `the statue's info shows {string}` / `… does not show {string}`: substring of `GetInspectString()`.

**Buttons** (found in `GetGizmos()` by text key: Mode `RescueStatue_Command_Mode`, Rescue `…_Rescue`, Rescue slaves `…_ToggleSlaves`, Rescue animals `…_ToggleAnimals`, Upgrade `…_Upgrade`, Cancel upgrade `…_CancelUpgrade`)
- `the statue shows the {string} button` / `does not show the {string} button`.
- `I press the statue's {string} button`: run the action or flip the toggle.
- `I use the statue's Rescue button on {string}`: enabled, targeting accepts the pawn, then run the action on it.
- `the statue's Rescue button can't target {string}` / `… can't target the corpse of {string}` (a pawn not on the map counts as refused).
- `the statue's Rescue button is disabled, saying how long until the next charge`: reason contains `TicksToNextCharge.ToStringTicksToPeriod()`.
- `trying the statue's rescue on {string} fails`: `TryRescueManual` returns false.
- `the statue's Upgrade button offers {string}` / `… does not mention {string}`: case-insensitive on label and description.

**Upgrades and refunds**
- `the statue has been upgraded to {string}`: orders and installs every stage up to that one.
- `{int} {string} is delivered to the statue`: put the material in the statue (split into stacks if needed) and call `Notify_HauledTo`. Not `TickRare`, which would add recharge time and break US6-7.
- `the statue still needs {int} {string}`, `the statue has no upgrade pending`, `the statue has the {string} upgrade pending`.
- `{int} {string} lie on the ground at \({int}, {int}\)` (not forbidden).
- `I let the game run until the statue reaches the {string} stage, at most {int} ticks`.
- `{int} {string} lie on the ground near the statue's spot`: total within 3 cells of where it stood.
- `the statue is deconstructed` / `the statue is destroyed`.
- `the {string} left near the statue's spot is the deconstruct share of {int}`: N × the def's deconstruct refund fraction, ±1.

**Placement and packing up**
- `placing a new rescue statue at \({int}, {int}\) is refused with the one-per-map message`: `GenConstruct.CanPlaceBlueprintAt` refused with the `RescueStatue_OnePerMap` text.
- `a packed-up second rescue statue lies at …`, `installing the packed-up second statue at … is refused with the one-per-map message`.
- `the statue is packed up`, `an install blueprint for the packed-up statue is placed at …`, `the packed-up statue is reinstalled at …` (direct spawn, state kept), `moving the statue to … is allowed`.
- `"Six" can make the rescue statue` / `can't make the rescue statue`: the recipe's skill check.

**Defs (no save)**: task T056, file `Pickle/Steps/DefSteps.cs`, used by `rescue-statue-defs.feature`. They read defs only and run at the main menu (still through `OnMain`). Shared rules: "the statue" is `ThingDef RescueStatue`; "the bill" is **the** `RecipeDef` whose `ProducedThingDef` is `RescueStatue` (none, or more than one, is a test failure naming what was found); "the stage table" is `RescueStatue.GetModExtension<RescueStatueExtension>().stages` (missing extension is a test failure). Any def name passed in quotes that doesn't exist is a **setup error** (`ctx.Require`), so a typo never makes a "can't" step pass. Failure messages name the expected and the actual values.

Exact step texts (final; the feature file uses them word for word):

1. `the sculptor's table offers a bill for the rescue statue`: the bill exists (rule above) and its `AllRecipeUsers` contains `ThingDef TableSculpting`.
2. `the rescue statue bill needs no research`: the bill's `researchPrerequisite` is null and `researchPrerequisites` is null or empty. (`RecipeDef.AvailableNow` is not used: it depends on a loaded game.)
3. `the rescue statue bill needs Artistic {int}`: the bill's `skillRequirements` has exactly one entry, for `SkillDefOf.Artistic`, with `minLevel` equal to N (exactly N, not "at least"), and no other skill.
4. `the rescue statue costs {int} stone blocks of any kind, {int} silver and {int} jade`: on the statue's ThingDef: `MadeFromStuff`; `stuffCategories` is exactly `[Stony]` ("any kind" of stone block); `costStuffCount` equals the first number; `costList` has exactly two lines, `Silver` with the second number and `Jade` with the third, and nothing else.
5. `the rescue statue can be made from {string}` / 6. `the rescue statue can't be made from {string}`: decided on **both** sides, which must agree: (a) `GenStuff.AllowedStuffsFor(RescueStatue)` contains the def, and (b) the bill's **stuff ingredient** (the `IngredientCount` that is not a fixed ingredient, i.e. `!IsFixedIngredient`; there must be exactly one) has a `filter` that `Allows` the def. "Can" passes only if (a) and (b) are both true; "can't" passes only if both are false; if they disagree the step fails and says which side accepts it. The fixed `Silver` and `Jade` cost lines don't count: "can't be made from Silver" means silver is not accepted as the statue's material.
7. `the rescue statue is {int} by {int}`: the statue's `size` is `IntVec2(first, second)` (x, z).
8. `the rescue statue has {int} stages`: the stage table has exactly N entries (FR-021: the built stage plus three upgrades = 4).
9. `stage {string} of the rescue statue has {int} charges and a {string} day cooldown`: the stage name, case-insensitive, maps to an index in the stage table: `built` = 0, `silver` = 1, `gold` = 2, `jade` = 3 (any other name, or an index past the table's end, is a setup error). That stage's `labelKey` must be `RescueStatue_Stage_Built` / `_Silver` / `_Gold` / `_Jade` respectively (catches a reordered table), its `maxCharges` equals the number, and its `cooldownDays` equals the quoted number parsed with the invariant culture (not a number is a setup error), within 0.001.
10. `stage {string} of the rescue statue costs {int} {string} to reach`: same name-to-index mapping and label check as 9; `built` is a setup error (it isn't reached by an upgrade). That stage's `upgradeCost` has exactly one line, whose `thingDef.defName` is the quoted def and whose `count` is the number, and nothing else.

The hauling def scenario uses Pickle's stock `def {string} exists`: nothing to implement.

**Load checks**: `the texture {string} exists`, `the text key {string} exists`, `no warnings involving Rescue Statue were logged while the game started`. Use Pickle's stock steps instead where they exist.

## Fixture: one master test save, built by the tests

Owner decision (2026-12-18 21:11, refines the 20:40 "no hand-made fixture" note). Nothing for the owner to make by hand.

- **What it is:** `Pickle/Fixtures/rescue-statue-base.rws`, plus its stamp `rescue-statue-base.fingerprint.txt`. Map defined in code (`MasterMap`, see custom steps): seed 20261218, 200×200, temperate forest, summer, Crashlanded quick-test start, starting colonists drafted in the pen (10..30, 10..30), no colony animals, no other pawns, test area (70..170, 80..120) bare unroofed Concrete, paused. The statue is **not** in the master: each scenario places it, so a change to the mod's statue never makes the master stale.
- **Built:** automatically, by `the master test save "rescue-statue-base" is up to date`, the first time it's needed. Expect one slow scenario (map generation, a few minutes) on a fresh machine or after a rebuild; every other scenario only loads.
- **Rebuilt only when:** the file or stamp is missing; the fingerprint no longer matches the definition; the file's hash doesn't match the stamp (it was changed after building); or it can't load cleanly after a game or mod update (game version or mod list differs from the stamp, or the once-per-run trial load logs an error or a warning involving Rescue Statue (see Log rule) or the map no longer matches the definition).
- **Never saved over:** every scenario loads the master with Pickle's stock step `the save "rescue-statue-base" is loaded`; anything a scenario saves (only US5-5 today) goes to its own new, uniquely named file in the normal save list and is deleted afterwards. US5-5 also checks `the master test save "rescue-statue-base" was not changed`, and the up-to-date step warns and rebuilds if the hash ever differs.
- **Loading:** Pickle's own fixture loading (the stock step, which finds `<mod>/Pickle/Fixtures/<name>.rws`) is used as is; the master is produced to match it: a normal `.rws` from `GameDataSaveLoader.SaveGame`, copied into that folder under the fixture name. A Pickle fixture *tag* (if there is one) is not used: it would load before the Background's up-to-date step could build or rebuild the file.
- **Between scenarios:** nothing to reset; each scenario starts from a fresh load. `the loaded map matches the master test map definition` re-quiets the storyteller (not kept in the save) and checks the map as setup errors.
- **Ideology:** always on in the test mod list, and the master is built with it. `@ideology` scenarios always run; US3-8 (`@no-ideology`) stays `@wip` plus manual M11/M12. Faking Ideology off with a patch was rejected: it would pass in a world that never exists. The run also has every DLC on, so Core-only behaviour is covered by the manual checks only.

**If building the master can't work** (quick-test start fails in an unattended run): (1) simplest: the owner installs and enables RimWorks.Quickstarts and the build starts from a `@quickstart` map instead; everything after (clearing, pen, save, stamp) stays the same. (2) Last resort: the owner saves one colony with Pickle's Save fixture button and the build routine starts from loading that instead of generating; the definition still clears and checks the same areas.

## Manual checks (for the playtest instructions)

1. **M1** Let a colonist go down far away at very low health. A glow and a sound appear where they land, nothing where they were. The message names them; clicking it jumps to them.
2. **M2** Use up all charges in manual mode. The Rescue button is greyed out and says how long until the next charge.
3. **M3** Click the mode button. Its icon and label clearly show Auto or Manual.
4. **M4** Order the statue at the sculptor's table. A colonist with Artistic under 7 won't take the bill; one with 7 or more makes it.
5. **M5** In a second colony you can place a statue; on the first map you can't place a second one.
6. **M6** A new statue looks like a plain brown tree, whatever stone it's made of.
7. **M7** After each upgrade the tree changes: silver, then gold lines, then green swirls. The packed-up statue shows the same look.
8. **M8** With Combat Extended, auto rescue still works.
9. **M9** No visible slowdown during a raid with the statue in auto mode.
10. **M10** Add the mod to an existing save: loads without errors, and the statue can be ordered.
11. **M11** Mod list Harmony + Core + Rescue Statue (no Ideology). Start a colony, spawn a statue in dev mode. It has no "Rescue slaves" button but does have "Rescue animals". Down a colonist and a colony animal far away at 5% health: in auto mode both are moved next to the statue and 2 charges are spent.
12. **M12** Same mod list: after the game starts and after a colony loads, the dev console shows no errors, and no warnings mentioning Rescue Statue (other warnings: note them, don't fail).

### C3 manual checks (upgrade work, 2026-12-19)

13. **M13** Click Upgrade on a statue and have the silver delivered. The statue still looks like the plain brown tree and still has 2 charges. Select it: the info says something like "Silver upgrade: 0% of the work done" and no longer says what it still needs.
14. **M14** Wait (or speed up) while a colonist with Construction switched on walks to the statue and works on it. A progress bar shows over them, the "% of the work done" line in the statue's info climbs, and when it reaches 100% the statue changes to the silver look, gets a charge, and the silver is used up.
15. **M15** Compare two builders, one with a high Construction skill and one with a low one, on the same upgrade (use a gold upgrade, 300 work). The skilled one finishes visibly faster, and they gain Construction experience while working (the skill bar moves).
16. **M16** Turn Construction off for every colonist (work tab). Deliver all the materials. Nobody does the work. Switch Construction back on for one colonist: they go and do it. A colonist who can't do Construction at all (disabled by backstory) never takes the job.
17. **M17** While a colonist is working, draft them, then undraft them. The "% of the work done" does not drop, and they carry on from where it was. Do the same with save and load, and by packing up the statue (minify) and installing it again.
18. **M18** With some work done, press "Cancel upgrade". The materials appear next to the statue, and ordering the same upgrade again starts at 0% work.
19. **M19** While an upgrade waits for work, let a colonist go down far away at very low health. The statue still moves them next to it, and a charge still comes back after its cooldown.
20. **M20** Turn on dev mode: a "DEV: finish upgrade work" button shows on the statue while an upgrade waits for work, and pressing it installs the upgrade. Turn dev mode off: the button is gone.
21. **M21** The work line and progress bar read fine in the inspect pane at 1.7 UI scale (no cut-off text), and gold shows "300" and jade "450" where the game shows the work amount (if it is shown anywhere other than the inspect line).

### C4 manual checks (no trading, 2026-12-19)

22. **M22** Call an orbital trade ship (comms console, with a powered trade beacon) and open the trade window. Put the packed-up statue (and, separately, a statue's materials as a control: some steel) within the beacon's range. The steel is offered in the "sell" list; the statue is not, and no other rescue statue entry shows up. Repeat with the statue installed at jade stage near the beacon: still not in the list.
23. **M23** Wait for a visiting trade caravan (or call one with dev mode "Trader caravan"), and open the trade window with a colonist. The statue is not in your sell list, and nothing in the trader's goods is a rescue statue. Open the window with a few different traders (bulk goods, exotic, combat supplies, a pirate merchant if present): none stocks one.
24. **M24** Send a caravan carrying the packed-up statue to a friendly settlement and open its trade window. The statue is not in the list of things you can sell. The caravan can still carry it, and you can still install it again afterwards.
25. **M25** Check the statue's info card: its market value is still shown (about 64,000 silver at jade) and the colony wealth total (Overview/Wealth tab or the wealth readout) still includes it. Packing up, installing, upgrading and refunds behave as before.
26. **M26** Known side effect (not a bug): the trade window is also where gifts are given, so you can't offer the statue as a gift to a faction. Confirm it just isn't listed.
27. **M27** If any other trading mod is in the list (extra traders, black market and so on), open its trade window and confirm the statue is not offered or stocked there either.

## C4 (2026-12-19): coverage and new steps

Tests: `@c4` scenarios in `rescue-statue-defs.feature` (3, no save) and `rescue-statue.feature` (9, master save); `loads-cleanly.feature` unchanged (the def check already exists). Filter `-Filter c4`.

| Spec | Test |
|---|---|
| FR-029 def says no trade | defs "US4-6 - ... can't be traded by the player or by any trader" |
| FR-029 value unchanged | defs "market value is not changed to zero"; live "still has its market value and still counts toward building wealth" |
| US4-6 installed, base stage | live "installed statue (base stage) can't be sold to an orbital trader" and "... a caravan trader" |
| US4-6 installed, jade | live "installed jade statue can't be sold to an orbital trader" (also caravan) |
| US4-6 packed up | live "packed-up statue can't be sold to an orbital trader / a caravan trader", "packed-up jade statue" |
| US4-7 no trader stocks it | defs "no trader kind in the game will trade or stock the rescue statue" (deterministic); live "generating the stock of every trader kind 20 times" (slow) |
| Unchanged: pack up / reinstall | live "can still be packed up and reinstalled" |
| Trade window, gifts, real traders | manual M22-M27 |

**New custom steps** (all game access inside `OnMain`):

*Defs, no save (DefSteps.cs):*
- `the rescue statue can't be traded by the player or by any trader`: `def.tradeability == Tradeability.None`; also `!def.tradeability.PlayerCanSell()`, `!def.tradeability.TraderCanSell()`, `!TradeUtility.EverPlayerSellable(def)`.
- `the rescue statue still has a market value above 0 silver`: `def.GetStatValueAbstract(StatDefOf.MarketValue, GenStuff.DefaultStuffFor(def)) > 0`. (The spec's "about 64,000 at jade" is approximate; the value itself is not asserted.)
- `no trader kind in the game will trade the rescue statue`: loop over every `DefDatabase<TraderKindDef>`: `!kind.WillTrade(statueDef)` and, for each `StockGenerator` in `kind.stockGenerators`, `!gen.HandlesThingDef(statueDef)`. Failure message names the kind and generator. Guard against a vacuous pass: require at least one trader kind, and that at least one kind's generators handle "Steel" (else setup error). Attach the number of kinds checked to the report.
  - **Amended 2026-12-19 after the first C4 run (21/22):** vanilla `StockGenerator_Tomes.HandlesThingDef` throws a NullReferenceException with no game loaded (it reads game state), for any def (SculptureLarge, Wall, Silver, Steel and the statue alike), and `TraderKindDef.WillTrade` throws through it. That is vanilla behaviour in the no-save context, not our def, and a throw is not what FR-029 / US4-7 forbid (they forbid the statue being traded or stocked). Rule: if a generator's `HandlesThingDef(statue)` throws, run the same call for a control def (`SculptureLarge`) on that generator in the same context. If the control throws the same exception type, record "not checkable without a game: <kind>, <generator>, <exception>" in an attachment and carry on (the live "generate the stock of every trader kind 20 times" scenario covers those generators in a real game, 10,020 generator runs, never a statue). Still a failure: a throw only for the statue (control does not throw), or any generator returning true for the statue. Use the same rule for `WillTrade`: if it throws, rely on the per-generator results, and the tradeability check in the first def scenario already covers its tradeability half. Guards stay: the step must have actually checked (no throw) at least one generator, must find the Steel control handled by at least one generator that did not throw, and must attach the count of generators checked and the count skipped as not checkable. Nothing is weakened for the statue itself.

*Live, master save (new file TradeSteps.cs):*
- `the statue can't be sold to the {string} trader`: "orbital" or "caravan" (other text is a setup error). Build an `ITrader` of that kind: orbital = `new TradeShip(<an orbital TraderKindDef>)`; caravan = a trader pawn / settlement of a non-hostile faction with a caravan `TraderKindDef` (whichever the developer can build without a world; if the real thing can't be made, a pawn trader with `TraderKind` set is enough, as `PlayerSellableNow` only reads the trader's kind). First require a control: `TradeUtility.PlayerSellableNow(<a Steel stack>, trader)` is true (setup error if not). Then assert `TradeUtility.PlayerSellableNow(statue, trader)` is false and `TradeUtility.EverPlayerSellable(statue.def)` is false. The statue is the installed one (`RequireStatue`).
- `the packed-up statue can't be sold to the {string} trader`: same, but the thing is `TestState.Of(ctx).StatueMinified` (set by "the statue is packed up"; none is a setup error). Assert `PlayerSellableNow(minified, trader)` is false. If it is true, that is the T060 code-fix case (the check must look at the inner thing); report it as a real failure.
- `the statue's market value is above 0 silver`: `statue.GetStatValue(StatDefOf.MarketValue) > 0`.
- `the map's building wealth includes the statue's market value`: `map.wealthWatcher.ForceRecount()` (or equivalent), then `WealthBuildings >= statue market value - 1`. If recounting in a test isn't possible, tell QA and this step becomes a manual check (M25).
- `generating the stock of every trader kind 20 times never produces a rescue statue`: for each `TraderKindDef`, 20 times: call each stock generator's `GenerateThings(tile, faction)` (tile -1 and no faction if that is accepted; otherwise a settlement tile of the player's map) and fail if any result is of def `RescueStatue` or a `MinifiedThing` holding one; destroy what was made. Skip generators that throw because they need a world not present, but count and attach how many ran; fail the step if none ran.

Reused steps: `the statue is at the {string} stage`, `the statue has been upgraded to {string}`, `the statue is packed up`, `the packed-up statue is reinstalled at (x, z)`.

**Fixtures:** none new (master save only).

**Assumptions to confirm:** (a) an installed building is never in a real trade window anyway, so its test covers the game's own check, not a window listing; (b) the trade-window listing itself (trade beacon plus `TradeDeal`) is manual (M22), because building a trade session in an unattended run is fragile; (c) the "caravan" trader can be a pawn trader if a settlement can't be made.

## C1 (2026-12-19): charge wisps, coverage and new steps

Tests: `@c1` scenarios in `rescue-statue.feature` (17, master save), `rescue-statue-defs.feature` (2, no save), `loads-cleanly.feature` (1, texture `RescueStatue_Wisp`). Filter `-Filter c1`. No pixels are tested: the scenarios ask the statue which spots it draws wisps at, through a read-only accessor that the drawing code itself must use (so a test passes only if the drawing follows it). Looks and flicker are manual.

| Spec (FR-030 / C1) | Test |
|---|---|
| Fill order 1 to 5 (pure table) | defs "the wisp fill order for 0 to 5 ready charges is the approved one"; "symmetrical ... never more than 5 spots" |
| Count = ready charges, built 0-2 | live "built stage (2 charges): 0, 1 and 2 ..." |
| Count = ready charges, silver 0-3, gold 0-4, jade 0-5, exact spots per count | live "silver / gold / jade stage ..." |
| Same five spots at every stage | live "the same ready-charge count uses the same spots at every upgrade stage" |
| Nothing for locked charges | live "a locked charge shows no wisp" |
| Nothing for used charges, after a rescue | live "after a rescue the wisp count drops by one" (jade 5 to 4), "the last charge spent leaves no wisps" |
| After a recharge | live "a recharge brings a wisp back, one at a time" |
| After an upgrade unlocking a charge | live "an upgrade that unlocks a charge adds a wisp at once"; "a part-done upgrade changes no wisps" |
| Save and load | live "saving and loading keeps the wisps" (3 of 4), "... with no ready charges still shows none" |
| Packed up draws none; minify and reinstall | live "a packed-up statue draws no wisps, and the reinstalled statue shows ... again", "... all its charges ready ..." |
| No logic change, no draw errors | live "drawing ... 60 times changes no charge, cooldown or recharge progress and logs no error"; "draws without errors at every count" (the existing rescue, recharge and upgrade scenarios are unchanged and must still pass) |
| Texture exists | loads-cleanly "the charge wisp has its texture" |
| Blue, bright core, soft glow, flicker, look at the tips, layering | manual M28-M33 |

**Accessors the developer must provide** (read-only, used by the drawing code itself):
- `Building_RescueStatue.WispSpotIndices`: `IReadOnlyList<int>` (or `int[]`) of the spots currently drawn. Spot numbers left to right: 0 = far left, 1 = upper left, 2 = top centre, 3 = upper right, 4 = far right. It is computed from the ready `Charges` and returns an empty list when the statue is not spawned (packed up, in a caravan). The order of the list does not matter to the tests (compared as a set).
- `WispSpots.SpotsFor(int readyCharges)`: static, no game needed, returns the spot indices for a count. Clamps below 0 to none and above 5 to the 5-spot result. `WispSpotIndices` must be `SpotsFor(Charges)` while spawned, and the draw code must loop over `WispSpotIndices`, not keep its own copy. (If the class or names differ, tell QA; the steps below are the only place that reads them.)
- A way to run the statue's draw path in a test: `DrawAt(Vector3 drawLoc, bool flip)` (the normal override) is enough. If wisps are drawn from elsewhere (for example `Print` or a map component), say so.

**New custom steps** (all game access inside `OnMain`; the file `Pickle/Steps/WispSteps.cs` is suggested):

*Defs, no save:*
- `the wisp spots for {int} ready charges are {string}`: the second text is a comma-separated list of spot names (`far left`, `upper left`, `top centre`, `upper right`, `far right`; case-insensitive; an unknown name is a setup error), empty text means none. Compare `WispSpots.SpotsFor(n)` with it as a set; fail naming expected and actual spots. Also fail on a duplicate index.
- `the wisp spots for every count from 0 to 5 are symmetrical left to right`: for each n, spot 0 is present iff spot 4 is, and spot 1 iff spot 3.
- `the wisp spots for {int} ready charges are the same as for {int}`: `SpotsFor(6)` equals `SpotsFor(5)` (clamp).

*Live, master save:*
- `the statue shows {int} wisps`: `WispSpotIndices.Count == n` (the text says "wisps" for 1 too). Also fail if `WispSpotIndices.Count != Charges` while spawned (the count must always equal the ready charges, whatever else the scenario checks).
- `the statue shows no wisps`: count 0.
- `the statue's wisps are at {string}`: same name list as above; `WispSpotIndices` equals it as a set (no duplicates, nothing extra). Must also equal `WispSpots.SpotsFor(Charges)`.
- `the statue's wisps do not include {string}`: the one spot name is not in `WispSpotIndices`.
- `the packed-up statue shows no wisps`: `TestState.Of(ctx).StatueMinified` (set by "the statue is packed up"; none is a setup error); its `InnerThing` is a `Building_RescueStatue` that is not spawned; `WispSpotIndices` is empty. Also assert the statue is not found spawned on the map.
- `the statue is drawn {int} times without errors`: start a log capture (`LogRule`, as the load steps do), call `DrawAt(statue.DrawPos, false)` n times, fail if any error is logged (warnings involving Rescue Statue count too, per the log rule). Call only on the main thread inside `OnMain`. If `DrawAt` can't run in an unattended run (needs a camera or a draw phase), tell QA: this step and its two scenarios become manual M33.

**Fixtures:** none new (master save only).

**Assumptions to confirm / ambiguities:**
1. The spec does not name the spot indices or an accessor; the names above are QA's proposal. The developer may rename them, but the steps then change with them.
2. Spec says "at most 5" and "0 to the number of unlocked charges": a statue can never hold more ready charges than its maximum, so "6 ready charges" is only the pure function's clamp. If the developer prefers no clamp (a throw or a null), tell QA and the one defs scenario "same as for 5" is dropped.
3. The upgrade scenarios use the C3 flow: delivering materials alone changes no wisp; the +1 ready charge (and its wisp) comes when the upgrade work is done (existing scenario US6-6 says 1 of 2, then 2 of 3).
4. The M-numbers: the request said "after M21", but M22 to M27 are already used by C4, so the C1 manual checks start at M28.
5. The statue's own tick, rescue, recharge and upgrade code is not touched by C1, so the existing scenarios are the "no logic change" proof; the new ones add a draw-only check on charges, recharge progress and cooldown.

### C1 manual checks (charge wisps, 2026-12-19)

28. **M28** Look at a new statue with 2 charges: two blue wisps hang at the upper left and upper right branch tips. They are teardrops of blue flame with a bright core and a soft glow, plain blue, not white or green. The tree stays easy to see behind them.
29. **M29** Step through the counts at jade (dev mode: the "set charges" gizmo, or use charges and recharge): 1 = top centre only; 2 = upper left and upper right; 3 = top centre plus those two; 4 = upper left, upper right, far left, far right; 5 = all five. At every count the picture looks balanced left to right, and it looks the same at silver, gold and jade (same five spots on the tree and ring).
30. **M30** The wisps flicker gently (slow size or brightness change, not a strobe) and the flicker is not identical for every wisp. Zoom in and out: they stay attached to the branch tips and scale with the statue. They draw above the tree and below the colonists and the selection box. Rotate the statue's facing if it can rotate: the wisps stay in the right place (or the statue doesn't rotate).
31. **M31** Use a charge (rescue a downed colonist): one wisp disappears at once. After the cooldown one comes back. Select the statue before and after: the number of wisps equals "Charges: N / M" in the info panel.
32. **M32** Pack the statue up (minify): no wisps on the packed-up item on the ground, in the stockpile or in the caravan. Reinstall it: the wisps for its ready charges are back. Save and load: same count after load. Upgrade silver: the new wisp appears when the work finishes, not when the materials arrive.
33. **M33** Night and day, and with many pawns on screen: the wisps stay visible (glow reads at night) and the game doesn't slow down. Dev log shows no errors while the statue is on screen (if the draw steps could not run in the test, also leave the statue on screen for a minute at each charge count).

## C3 (2026-12-19): coverage, new steps and decisions

Tests: `@c3` scenarios in `rescue-statue.feature` (filter `-Filter c3`), three `@c3` scenarios in `rescue-statue-defs.feature`, `loads-cleanly.feature` (JobDef `RescueStatue_DoUpgradeWork`, text key `RescueStatue_Inspect_UpgradeWork`).

| Spec | Test |
|---|---|
| US6-2, 3, 4, 6, 7 (changed) | the existing scenarios, now with "the rest of the upgrade work is done" before the stage check; the real hauling scenario also does the work |
| US6-8 delivery alone | "US6-8 - silver / gold / jade: delivering all the materials alone does not install" |
| US6-8 work below / at the amount | "US6-8 - silver ... in pieces", "gold: 299 / 300", "jade: 449 / 450", "work beyond the amount" |
| US6-8 colonist does it, Construction on | real-ticks "a colonist with Construction on goes to the statue and does the work" (skill 10, XP checked) |
| US6-8 Construction off, materials missing | real-ticks "Construction switched off", "not all the materials delivered"; work giver steps |
| US6-9 interrupt, save/load, minify | "kept when interrupted" (real ticks), "kept through saving and loading" (silver and gold), "packed up and reinstalled" |
| US6-9 cancel | "cancelling drops the materials ... loses the work" |
| US6-10 | "still rescues, and spends and gets back charges", "waits for materials", "manual mode", real-ticks "all materials and some work" |
| FR-028 amounts, FR-025 | defs scenarios (9000/18000/27000 raw = 150/300/450, +150 per level); save/load, minify; old save without saved work |
| FR-028 speed, XP, progress bar | speed and bar manual (M15, M14); XP checked in the real-ticks scenario |
| Dev gizmo | two scenarios (dev on, dev off), plus M20 |

Decisions and assumptions (to confirm): (a) JobDef and WorkGiverDef are both named `RescueStatue_DoUpgradeWork`; (b) the Keyed key for the inspect line is `RescueStatue_Inspect_UpgradeWork` and reads "<Silver|Gold|Jade> upgrade: N% of the work done" (T059's example); (c) installing resets the work and leftover work is not carried to the next upgrade (T059 says installing resets it; the spec is silent); (d) while the materials are incomplete the inspect line shows "still needs", and only after that the work line.

**New custom steps** (all inside `OnMain`; work numbers in steps are displayed units, the step multiplies by 60 for raw):

*Existing step to change:* `the statue has been upgraded to {string}` (UpgradeSteps.cs): after delivering a stage's cost, also call `DoUpgradeWork(UpgradeWorkLeft)`, then require the stage was reached. `Deliver` stays as is (it must no longer install by itself).

*Defs, no save:*
- `stage {string} of the rescue statue needs {int} raw work to install, shown in the game as {int}`: `stages[i].upgradeWork == raw` and `raw / 60f` equals the shown number (within 0.01). Stage "built" or an unknown name is a setup error.
- `each upgrade of the rescue statue needs {int} more displayed work than the one before`: `upgradeWork / 60` of stage 1 equals N, and each later stage is N more than the previous.
- `the rescue statue's upgrade work giver is for Construction work and needs Manipulation`: find the WorkGiverDef whose `giverClass` is `WorkGiver_DoRescueStatueUpgradeWork` (none is a setup error); `workType == Construction`; `requiredCapacities` contains Manipulation. (`def "RescueStatue_DoUpgradeWork" exists` is the stock step; it must find the JobDef.)

*Statue state (main thread):*
- `the rest of the upgrade work is done`: needs a pending upgrade with all materials delivered (else setup error); calls `DoUpgradeWork(UpgradeWorkLeft)`.
- `{int} work is done on the statue's upgrade`: same requirement; `DoUpgradeWork(n * 60f)`.
- `the statue's upgrade work done is {int} of {int}`: needs a pending upgrade; total = `stages[PendingStage].upgradeWork / 60`; done = total - `UpgradeWorkLeft / 60`; both equal the numbers (within 0.01).
- `the statue has no upgrade work done`: the saved `upgradeWorkDone == 0` (expose a read-only `UpgradeWorkDone`); works with or without a pending upgrade.
- `I note the statue's upgrade work done` and `the statue's upgrade work done is unchanged`: store and compare `UpgradeWorkDone`. `the statue's upgrade work done is at least {int} work`: `UpgradeWorkDone >= n * 60 - 0.01` (so "at least 61" means more than 60 done).
- `the statue has all the materials for its upgrade delivered` / `the statue does not have all the materials for its upgrade delivered`: `MaterialsDelivered` (pending upgrade required).
- `the statue holds {int} {string}`: total stack count of that def in `GetDirectlyHeldThings()`; `the statue holds no delivered materials`: that container is empty.
- `I save and reload the game with the statue's saved upgrade work removed`: like the threshold one: save, delete the `upgradeWorkDone` node of the statue from the file, load, re-find the statue.
- `dev mode is switched on` / `dev mode is switched off`: set `Prefs.DevMode`; restore the old value when the scenario ends. `the statue shows the dev button {string}` / `the statue does not show the dev button {string}`: `GetGizmos()` has a `Command` whose label contains the text, ignoring case ("finish upgrade work"). `I press the statue's dev button {string}`: runs that Command's action.
- The existing `the statue's info shows {string}` is used with "Silver upgrade: 0% of the work done" and "... 40% ..." (T059's wording). If the Keyed text differs, tell QA to change the scenarios, or use the same text.

*Colonists:*
- `{string} is set to do only the work {string}`: the second text is a comma-separated list of WorkTypeDef names ("Hauling, Construction"); those get priority 1, every other work type 0. A listed type the pawn can never do (backstory) is a setup error; the "new colonist" helper should therefore create pawns that can do Construction, Hauling and Cleaning.
- `the Construction skill of {string} is set to {int}`: level N, XP 0, no passion.
- `I note the Construction experience of {string}` / `the Construction experience of {string} has grown`: level and XP since last level; grown means a higher level, or the same level and more XP.
- `{string} is working on the statue's upgrade` / `{string} is not working on the statue's upgrade`: the pawn's current job def is `RescueStatue_DoUpgradeWork` with the statue as target.
- `I let the game run until {string} is working on the statue's upgrade, at most {int} ticks`: like `RunUntilStage` (chunks of 60 `DoSingleTick`, polling in between, TimeoutSeconds 300); fails if not reached.
- `the upgrade work giver has a job for {string} at the statue` / `... has no job for {string} at the statue`: ask `WorkGiver_DoRescueStatueUpgradeWork` (`HasJobOnThing` / `JobOnThing`, not forced) for that pawn and the statue; a job means one with the upgrade work JobDef. It does not look at work priorities.
- `the current job of {string} is interrupted`: `pawn.jobs.EndCurrentJob(JobCondition.InterruptForced)`.

## Health in tests (owner decision 2026-12-18 23:13)

The test helper can't push a pawn below about 8.3% health (all limbs gone, vital parts untouchable), so exact targets of 8, 7, 6, 5 or 4% failed in setup. The rule is unchanged ("10% or less is rescued, above is not"); only how the tests ask for health changed.

- Under 10%: the scenarios say "with health below 10%" (any value under 10%) and never an exact number. Scenarios where the number was incidental use only this.
- Comparing pawns: "..., lower than "X"" (clearly lower than X, both under 10%); the Then steps assert the order only. Scenarios that use it: US1-6 (Ana, then Cal lower than Ana, then Bea lower than Cal; Bea and Cal rescued, Ana not), US3-3 (Rex, then Ana lower than Rex, then the slave Sol lower than Ana, so a wrongly rescued slave would take a charge first), US3-4 (Ana, then the animal Rex lower than Ana, same idea). In all three the pawn that must be skipped or left is placed at the order position it had before (US1-6 Ana highest; US3-3 and US3-4 the skipped pawn lowest), so the order the tests rely on is the same as before.
- Kept exactly as they were: 10% (US1-1 exactly 10%), 30% (US1-2), 40% (US1-2 bleeding slowly, US1-7), 60% (US2-1, US2-3), 50% (US2-4, in this file).
- Both sides of the line are still covered: 10% and 30% to 60% stay exact, everything below goes through "below 10%".
- No scenario needs equal health (no ties); no "same health as" step was added. The 2-tile edge scenario puts three pawns at "below 10%" and asserts only on distance.
- Dropped precision, stated plainly: a bug that treats, say, "9.0% or less" as the line (instead of "10% or less") would no longer be caught between 9.0% and 10% by a below-10% scenario. The exactly-10% scenario still catches a line set below 10%, and the above-10% scenarios catch a line set above it.

## Spec questions and the choices made

1. **Fully walled-in statue.** quickstart.md said the pawn lands on the nearest reachable cell; the spec says the spot must be walkable from the statue. Tests follow the spec: fully enclosed means no rescue and no charge spent. quickstart.md and T051 were corrected to match (Lead Developer).
2. **Ideology**: always on in the test run (fixed mod list); without Ideology is manual (M11, M12). T036's "skip" became a setup error via `ctx.Require`.
3. **"Within 2 tiles"** is measured straight out from the edge of the 2×2 footprint (data-model.md). Only 1, 2 and 3 cells east are tested.
4. **Buttons** are found by text key. The Upgrade label is only an example in the contract, so tests check it contains "500 silver", "200 gold" and so on.
5. **Destroyed statue refund** has no number in the spec, so only "delivered upgrade materials are dropped" is tested. Deconstruct expects (500 base + 500 upgrade) × the def's refund fraction (data-model.md).
6. **Statue under construction** is a frame without the statue's code, so it's safe by design and has no test.
7. **Inspect text** is checked in English.
8. **Defs steps (2026-12-18, after the first test run).** Decided without asking (unattended run): "needs Artistic 7" means exactly 7, the only skill (FR-001 gives 7; a higher number would wrongly lock out Artistic 7 colonists, a lower one would let weaker ones make it). "Can be made from X" must hold on both the ThingDef's allowed stuff and the bill's stuff ingredient, so the bill the player sees and the def can't drift apart. FR-021's "three upgrades" is now also checked as "4 stages", so an extra stage can't slip in unnoticed; this adds a check, it weakens nothing. The FR-021 scenario was renamed to say so.
9. **Vanilla warnings (owner decision 2026-12-18 21:50).** RimWorld's own and DLC warnings don't fail a load or loads-cleanly. Only errors, and warnings whose message or stack trace involves Rescue Statue (namespace, including the test steps', package ID, folder or files, defs), fail. Ignored warnings are attached to the report with a count. This replaces the earlier "repair the ideoligions" and "narrow allow-list" routes; no runs are spent making the master produce zero vanilla warnings. The `Ideoligions` definition value goes; `DefinitionVersion` stays 2 because the seed fix is real. FR-026 and SC-001 in spec.md are read the same way (see the spec's Clarifications).
10. **US1 landing edge test fixed (2026-12-19, after the 16/18 run).** The @us1 "every rescue lands the pawn on a standable cell" scenario used a colony animal, but animal rescue is US3 (T034). The animal (Rex) is replaced there by a second colonist ("Ben"), and the animal case moved to a new @us3 scenario with the same landing check.
