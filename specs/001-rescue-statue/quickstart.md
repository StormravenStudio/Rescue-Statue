# Quickstart: checking Rescue Statue works

How to build the mod, run its tests and check the parts tests can't see. The QA Analyst turns
the scenario map below into `Pickle/Features/rescue-statue.feature` and the manual checks.

## Prerequisites

- RimWorld 1.7 with the Harmony mod (Workshop 2009463077). Pickle 1.7 for the automated tests.
- Paths from `E:\RimWorldDev\Directory.Build.props` (`RimWorldPath`, `RimWorldModsPath`).
- .NET SDK with net10.0.

## Build

```powershell
dotnet build E:/RimWorldDev/RescueStatue/Source/RescueStatue.csproj          # -> Assemblies/RescueStatue.dll, copied to the Mods folder
dotnet build E:/RimWorldDev/RescueStatue/Pickle/Steps/RescueStatueSteps.csproj  # -> Pickle/Assemblies/
```

Expected: 0 errors, 0 warnings that matter. The post-build copy puts About, Assemblies,
Defs, Languages, Textures and Pickle into `<Mods>/RescueStatue`.

## One master test save (owner decision 2026-12-18 21:11)

The test map is defined in code (`MasterMap`: fixed seed, 200x200, cleared test area, colonists
parked drafted in a pen). The first scenario builds it once into `Pickle/Fixtures/rescue-statue-base.rws`
with a fingerprint stamp; every scenario loads it and never saves over it. It is rebuilt only when
the definition, game version or mod list changes, or it fails to load cleanly. The steps spawn
everything else (statue, colonists, prisoners, enemies, slaves). Nothing to make by hand.
Details and fallbacks: qa-report.md, "Fixture: one master test save, built by the tests".

## Run the tests

```powershell
powershell -ExecutionPolicy Bypass -File E:/RimWorldDev/_studio/scripts/run-tests.ps1 -Mod RescueStatue
```

Expected: every scenario in `loads-cleanly.feature` and `rescue-statue.feature` passes. The
report goes to `E:/RimWorldDev/_pickle-reports/`. Run once with Ideology off and once with it
on if the setup allows (SC-001, US3-8).

## Scenario map (spec → how it's checked)

P = Pickle scenario, M = manual check (below).

| Spec scenario | Check |
|---|---|
| US1-1 auto rescue at ≤10% | P: statue Auto with 2 charges, colonist downed 40 cells away at 8%; `DoAutoCheck()`; pawn touches the footprint, charges = 1 |
| US1-2 above 10% not rescued, then rescued | P: 30% health, check, not moved; lower to 9%, check, moved |
| US1-7 bleed-out rule | P: health > 10% with bleeding so `TicksUntilDeathDueToBloodLoss` < 5000; check, moved |
| US1-3 flash and message | P: a message containing the pawn's name was posted. M1: flash and sound seen and heard |
| US1-4 never heals | P: hediff list (def, part, severity), downed state and equipment the same before and after (SC-003) |
| US1-5 no charges, then recharge | P: charges 0; check, not moved; advance one cooldown; check, moved |
| US1-6 lowest health first | P: 3 eligible pawns at 9/5/7%, 2 charges; the 5% and 7% pawns are moved, the 9% pawn isn't |
| US2-1 manual rescue at any health | P: Manual, colonist downed at 60%; `TryRescueManual`; moved, charge spent |
| US2-2 manual mode doesn't auto-rescue | P: Manual, pawn at 5%, `DoAutoCheck()`; not moved |
| US2-3 no charges disables the button | P: disabled reason on the Rescue gizmo is set and mentions the time. M2: tooltip reads well |
| US2-4 ineligible pawns can't be picked | P: `IsEligible(manual:true)` false for a standing colonist, prisoner, guest, enemy, wild animal; corpse not a pawn target |
| US2-5 mode toggle | P: the gizmo's action flips Mode both ways. M3: icon and label show the mode |
| US2-6 no Rescue button in auto | P: no `Command_Target` among the gizmos in Auto |
| US3-1 toggles start on | P: new statue, both true |
| US3-2 slaves and animals rescued | P (Ideology): slave at 5%, animal at 5%, both moved |
| US3-3 slave toggle off | P (Ideology): slave not moved, colonist and animal moved |
| US3-4 animal toggle off | P: animal not moved |
| US3-5 colonists can't be turned off | P: both off, colonist moved |
| US3-6 manual ignores toggles | P (slave part needs Ideology): both off, Manual, slave and animal rescued |
| US3-7 never others | P: prisoner, guest, enemy, wild animal at 5%, both modes; none moved (SC-004) |
| US3-8 no slave toggle without Ideology | P (Ideology off): no slave toggle gizmo; colonist rescue works |
| US3-9 beds | P: colonist on a sleeping spot at 5%, animal on an animal bed at 5%; Auto, not moved; Manual, both moved |
| US4-1 bill available, cost | P: `DefDatabase<RecipeDef>` has a recipe making RescueStatue, users include TableSculpting, no research prerequisite; ThingDef cost 500 stuff (Stony), Silver 500, Jade 50 |
| US4-2 Artistic 7 | P: recipe `skillRequirements` Artistic 7; `PawnSatisfiesSkillRequirements` false at 6, true at 7. M4: a colonist under 7 won't take the bill |
| US4-3 one per map | P: `PlaceWorker_OnePerMap.AllowsPlacing` refuses with a statue (and with an install blueprint) on the map; allows when moving the same one |
| US4-4 other map allowed | M5: second map (a new settlement or a pocket map) allows placement. P if a second map is cheap in the fixture |
| US4-5 starts full, Auto, toggles on, brown | P: Charges 2, Stage 0, Auto, both toggles true. M6: brown tree drawn |
| US5-1 2 of 2, 3 days | P: MaxCharges 2, CooldownTicks 180000 |
| US5-2 one charge per period | P: spend 2; advance 180000 ticks, Charges 1; another 180000, Charges 2 |
| US5-3 no build-up at max | P: at max, advance; RechargeTicks stays 0 |
| US5-4 time to next charge shown | P: inspect string contains the next-charge line when below max |
| US5-5 save/load keeps state | P: set charges 1, rechargeTicks partway, Manual, toggles off, stage 2, pending upgrade with some delivered; save and load; all the same (SC-008) |
| US6-1 only silver offered first | P: at stage 0 the Upgrade gizmo names silver; after silver, gold; after jade, none |
| US6-2..4 each upgrade | P: order, put the full cost into the container (or let a hauler do it); Stage, MaxCharges and CooldownTicks match the table. M7: each look drawn right |
| US6-5 needs shown, cancel drops | P: partial delivery; `StillNeeded` right; cancel; materials on the ground next to the statue, PendingStage -1 |
| US6-6 +1 charge right away | P: charges 1 of 2, install silver, charges 2 of 3 |
| US6-7 carry-over | P: rechargeTicks 160000 at stage 0, install silver (cooldown 150000); next TickRare gives a charge |
| Edge: no free space | P: other pawns on every cell touching the footprint, the pawn lands on the nearest free cell that can be walked to; walls on every touching cell but one, the pawn lands in the gap; walls on every touching cell (fully enclosed, nothing can be walked to from the statue), no rescue and no charge spent |
| Edge: carried pawn | P: pawn carried by another pawn (not spawned); not eligible |
| Edge: already within 2 cells | P: Auto, pawn 1 cell from the statue at 5%; not moved |
| Edge: minified | P: minify; ticks don't change state; reinstall; state kept |
| Edge: deconstruct refund | P: stage 1, deconstruct; silver dropped ≈ 500 × fraction; delivered-but-uninstalled materials dropped |
| Haul upgrade materials | P: order silver with 500 silver in a stockpile; advance ticks with a free hauler; upgrade installed. Run as its own scenario, with a generous tick limit |
| SC-001 clean load | P: `loads-cleanly.feature` (no errors or warnings, with and without Ideology) |
| SC-009 performance | M9: a normal-size colony in a raid, no visible slowdown; the dev-mode tick profiler shows the statue's TickRare is tiny |

## Manual checks (go to the customer's playtest instructions in player language)

- **M1** A rescue shows a glow and plays a sound where the pawn appears, and nothing where they left. The message names them and jumps to them when clicked.
- **M2** With no charges, the rescue button is greyed out and says how long until the next charge.
- **M3** The mode button clearly shows Auto or Manual.
- **M4** A colonist with Artistic below 7 won't make the statue; one with 7 or more will.
- **M5** A second statue can be placed on another map (a second colony), but not on the same one.
- **M6** A new statue is a plain brown tree.
- **M7** After each upgrade the tree changes: silver, then gold lines, then green swirls. The packed-up (minified) statue shows the same look.
- **M8** (if available) With Combat Extended loaded, auto rescue still works for a pawn downed and close to death.
- **M9** No visible slowdown during a raid with the statue in auto mode.
