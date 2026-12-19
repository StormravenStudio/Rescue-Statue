# QA report: Rescue Statue tests (step 5, tests first)

Written by the QA Analyst before any code. Test files:

- `Pickle/Features/rescue-statue.feature`: behaviour tests. Every scenario loads the fixture `rescue-statue-base` and places a statue at (100, 100). Tags: `@us1`–`@us6`, `@edge`, `@ideology`, `@no-ideology`, `@slow`, `@fixture:rescue-statue-base`. "N cells east of the statue" means cell (101+N, 100): 1 cell east touches the statue, 2 is inside the area auto mode skips, 3 is just outside it.
- `Pickle/Features/rescue-statue-defs.feature`: no save needed (`@no-fixture`). Bill, cost, allowed stone, Artistic 7, 2×2 size, stage table.
- `Pickle/Features/loads-cleanly.feature`: loads after Harmony; `RescueStatue`, `Make_RescueStatue`, `RescueStatue_HaulUpgradeMaterials` exist; the 4 stage textures and every text key exist; no errors or warnings at startup.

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
| US3-1 to US3-9 | one or more "US3-n - …" scenarios each (slave ones tagged @ideology, US3-8 @no-ideology) |
| US4-1, US4-2 | defs file, plus "US4-2 - … Artistic 6 can't…; Artistic 7 can"; a colonist actually taking the bill is manual (M4) |
| US4-3 | four "US4-3" scenarios: new, stored, waiting to be installed, moving the same statue (allowed) |
| US4-4 | manual (M5) |
| US4-5 | "US4-5 - a newly finished statue…" (texture path); the art is manual (M6) |
| US5-1 to US5-5 | one "US5-n" scenario each (US5-5 = save and reload) |
| US6-1 to US6-7 | one "US6-n" scenario each, plus a real hauling scenario for US6-2 (@slow) and a second US6-7; looks manual (M7) |
| Edge cases | not rescued twice; 2-tile skip at 1/2/3 cells; manual within 2 tiles; touching cells taken by pawns; walls with one gap; fully walled in; carried pawn; dies before the check; packed up and reinstalled; deconstruct refund; delivered materials dropped when destroyed; always lands on a standable cell |
| Other map, added to an existing save | manual (M5, M10). Mental state not tested |
| SC-001 | loads-cleanly.feature |
| SC-009 | manual (M9) |

## Custom steps the developer must implement

Every step touches the game, so it runs inside `OnMain`. Pickle matches on the text only (Given/When/Then ignored), so set and check steps use different wording on purpose. The exact texts are in the feature files; this lists what each must do.

**Common**
- `a finished rescue statue stands at \({int}, {int}\)`: spawn `RescueStatue` (granite blocks, player faction, north, cells cleared); it is "the statue" for the scenario. Start recording messages (a Harmony postfix on `Messages.Message` inside the steps DLL is fine) and note the letter count.
- `the colony's standing colonists are drafted`: so nobody carries test pawns away during real-tick scenarios.
- `the statue runs its auto check`: `DoAutoCheck()`.
- `the statue is ticked for {int} ticks`: only the statue's `TickRare()`, N/250 times; N not a multiple of 250 is a setup error.
- `the game runs for {int} ticks`: real game ticks.
- `I save and reload the game`: wrap Pickle's stock save step if there is one; afterwards look the statue (one per map) and each named pawn (by ID) up again.
- `Ideology is active` / `Ideology is not active`: setup error (`ctx.Require`) if wrong.

**Making pawns** (the steps keep the test name; it isn't set on the pawn)
- `a downed {word} {string} lies {int} cells east of the statue with {int}% health`. Types: `colonist`, `slave`, `colony-animal`, `prisoner`, `guest` (non-hostile visitor), `enemy`, `wild-animal`. Downed, alive, not bleeding. `SummaryHealthPercent` at most X% and no more than 1.5 points below (US1-6 depends on the order). Something like anaesthetic may keep a high-health pawn downed.
- `… with {int}% health and bleeding out in under 2 hours`: assert bleeding and `TicksUntilDeathDueToBloodLoss < 5000`.
- `… with {int}% health and bleeding slowly, more than 4 hours from death`: more than 10000 ticks left.
- `… with {int}% health, bleeding and with blood loss`: untreated bleeding wound plus `BloodLoss`.
- `a downed {word} {string} has collapsed on a {string} {int} cells east of the statue with {int}% health`: spawn that bed def (default material, ours); pawn lies on its cell, not in it.
- `a downed {word} {string} lies in a {string} {int} cells east of the statue with {int}% health`: pawn actually in the bed (`CurrentBed` not null).
- `a new colonist {string} stands {int} cells east of the statue`; `a new colonist {string} with Artistic {int} stands {int} cells east of the statue` (not incapable of Artistic).
- `the health of {string} drops to {int}%`, `{string} dies` (corpse stays), `{string} picks up {string}`, `{string} puts {string} down`.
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

**Defs** (no save): `the sculptor's table offers a bill for the rescue statue`, `the rescue statue bill needs no research`, `the rescue statue bill needs Artistic {int}`, `the rescue statue costs {int} stone blocks of any kind, {int} silver and {int} jade`, `the rescue statue can be made from {string}` / `can't be made from {string}`, `the rescue statue is {int} by {int}`, `stage {string} of the rescue statue has {int} charges and a {string} day cooldown`, `stage {string} of the rescue statue costs {int} {string} to reach`.

**Load checks**: `the texture {string} exists`, `the text key {string} exists`, `no warnings were logged while the game started`. Use Pickle's stock steps instead where they exist.

## Fixture needed

`Pickle/Fixtures/rescue-statue-base.rws`, made once by the owner in game with Pickle's Save fixture button:
- Small Core-only colony, map at least 200×200, at least one colonist.
- Cells x 85–150, z 90–112: flat, standable, unroofed, not fogged, no buildings, no blocking plants or water, none of the fixture's own pawns.
- Colonists, animals and the base at least 20 cells from that area.
- No silver, gold, jade, sculptor's table or skills needed.
- Saved with the mods it will be tested with (Harmony and this mod).

The `@ideology` scenarios need either a second save made with Ideology on, or confirmation that the Core save loads cleanly with Ideology on. A wrong environment fails as a setup error; filter runs by tag.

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

## Spec questions and the choices made

1. **Fully walled-in statue.** quickstart.md said the pawn lands on the nearest reachable cell; the spec says the spot must be walkable from the statue. Tests follow the spec: fully enclosed means no rescue and no charge spent. quickstart.md and T051 were corrected to match (Lead Developer).
2. **Ideology fixture**: see Fixture needed. T036's "skip the way the template README describes" has no counterpart in the README; filter by tag instead.
3. **"Within 2 tiles"** is measured straight out from the edge of the 2×2 footprint (data-model.md). Only 1, 2 and 3 cells east are tested.
4. **Buttons** are found by text key. The Upgrade label is only an example in the contract, so tests check it contains "500 silver", "200 gold" and so on.
5. **Destroyed statue refund** has no number in the spec, so only "delivered upgrade materials are dropped" is tested. Deconstruct expects (500 base + 500 upgrade) × the def's refund fraction (data-model.md).
6. **Statue under construction** is a frame without the statue's code, so it's safe by design and has no test.
7. **Inspect text** is checked in English.
