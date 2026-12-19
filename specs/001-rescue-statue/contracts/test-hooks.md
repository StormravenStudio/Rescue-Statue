# Contract: test hooks for the Pickle steps

The custom steps (`Pickle/Steps/`, a separate DLL) drive the statue through **public**
members of the mod assembly. The shipped mod has no test-only code. These members are public
so the steps can use them, and the Code Reviewer should treat them as a stable API within
this feature.

## Building_RescueStatue (public)

| Member | Use in tests |
|---|---|
| `int Stage { get; }` | check the stage after an upgrade |
| `int Charges { get; }` | check charges spent and returned |
| `int MaxCharges { get; }`, `int CooldownTicks { get; }` | check the FR-018 table |
| `int RechargeTicks { get; }`, `int TicksToNextCharge { get; }` | recharge and carry-over checks |
| `RescueMode Mode { get; set; }` | switch modes without the UI |
| `bool RescueSlaves { get; set; }`, `bool RescueAnimals { get; set; }` | toggles |
| `int PendingStage { get; }` | upgrade state |
| `void OrderUpgrade()`, `void CancelUpgrade()` | same as the gizmos |
| `int StillNeeded(ThingDef def)` | delivered and remaining amounts |
| `bool TryRescueManual(Pawn p)` | what the Rescue gizmo does after targeting (checks mode, charges, eligibility; returns whether it moved the pawn) |
| `void DoAutoCheck()` | what `TickRare` does for auto mode, so tests don't have to wait |
| `void DebugSetCharges(int n)` | set state for a test (clamped). Also used by a dev-mode gizmo, so it isn't test-only. |

## RescueUtility (public static)

`IsEligible`, `IsCloseToDeath`, `IsInBed`, `TryFindLandingCell`, as in data-model.md.

## What the steps do themselves (not mod code)

- Spawn a statue (`ThingMaker.MakeThing(def, stuff)` + `GenSpawn.Spawn`), a pawn, a slave
  (Ideology only), an animal, a prisoner, an enemy, a wild animal.
- Down a pawn and bring overall health to 10% or less, and give them bleeding wounds for the
  bleed-out rule, by adding injuries/hediffs with vanilla `HealthUtility` / `DamageInfo` calls.
- Put a pawn in a bed or sleeping spot.
- Advance time: call `TickRare` (or `Find.TickManager.DoSingleTick` in a loop) on the main thread.
- Record the hediff list before and after a rescue (def, part, severity) to compare (SC-003).
- Minify and reinstall the statue. Save and reload with the stock Pickle save steps.

Every step that touches the game runs inside `OnMain(...)`
(`_studio/templates/pickle-steps/README.md`, rule 3).
