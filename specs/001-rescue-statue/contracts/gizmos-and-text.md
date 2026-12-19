# Contract: gizmos, inspect text and messages

Everything the player sees. All text goes through Keyed strings in
`Languages/English/Keyed/RescueStatue.xml`, with no hard-coded English in C#.
Exemption: dev-mode-only text (the "DEV: ..." gizmo) stays hard-coded, as in vanilla.

## Gizmos (`Building_RescueStatue.GetGizmos`, after `base.GetGizmos()`)

Shown only for a spawned statue of the player's faction.

| # | Gizmo | Type | Shown when | Disabled when (reason key) | Spec |
|---|---|---|---|---|---|
| 1 | Mode | `Command_Action` (icon switches ModeAuto/ModeManual) | always | never | FR-013, US2-5 |
| 2 | Rescue | `Command_Target` | `mode == Manual` only | `charges == 0` → `RescueStatue_NoCharges` (with time to the next charge) | FR-010, FR-012, US2-3/6 |
| 3 | Rescue slaves | `Command_Toggle` | `ModsConfig.IdeologyActive` | never | FR-006, FR-008 |
| 4 | Rescue animals | `Command_Toggle` | always | never | FR-008 |
| 5 | Upgrade | `Command_Action` | `pendingStage == -1 && stage < last` | never (ordering is free; hauling does the rest) | FR-021, US6-1 |
| 6 | Cancel upgrade | `Command_Action` | `pendingStage != -1` | never | FR-022, US6-5 |

- **Rescue targeting**: `TargetingParameters { canTargetPawns = true, canTargetBuildings = false, canTargetItems = false, mapObjectTargetsMustBeAutoAttackable = false, validator = t => t.Thing is Pawn p && RescueUtility.IsEligible(p, this, manual: true) }`.
  On a valid target: `if (RescueUtility.DoRescue(this, p)) charges--`. Ineligible pawns can't
  be picked, because the validator refuses them (US2-4).
- The Upgrade gizmo's label and description name the next stage and its cost, e.g.
  "Upgrade: silver (500 silver)".
- The toggles have no effect in manual mode. Their descriptions say "Auto mode only".

## Inspect string (`GetInspectString`)

Lines in this order, each a Keyed format:
1. `RescueStatue_Inspect_Stage`: "Stage: {0}" (Built / Silver / Gold / Jade)
2. `RescueStatue_Inspect_Charges`: "Charges: {0} / {1}"
3. If below max, `RescueStatue_Inspect_NextCharge`: "Next charge in: {0}" (`ToStringTicksToPeriod()`). Otherwise `RescueStatue_Inspect_Cooldown`: "Recharge time: {0} per charge"
4. `RescueStatue_Inspect_Mode`: "Mode: {0}" (Auto / Manual)
5. If an upgrade is pending, `RescueStatue_Inspect_UpgradeNeeds`: "Upgrading to {0}: still needs {1}" (for example "silver: still needs 320 silver")

This covers FR-020, US5-1/4 and US6-5.

## Messages

| Key | Text (English) | When | Type |
|---|---|---|---|
| `RescueStatue_Rescued` | "{0} was pulled to safety by the Rescue Statue." | every successful rescue | `MessageTypeDefOf.PositiveEvent`, LookTargets = pawn |
| `RescueStatue_UpgradeInstalled` | "The Rescue Statue has been upgraded: {0}." | an upgrade is installed | `PositiveEvent`, LookTargets = statue |
| `RescueStatue_OnePerMap` | "Only one Rescue Statue can stand on each map." | PlaceWorker refusal | (placement reject text) |
| `RescueStatue_NoCharges` | "No charges left. Next charge in {0}." | disabled Rescue gizmo | (disabled reason) |

No letters (FR-016).

## Keyed list (minimum)

`RescueStatue_Rescued`, `RescueStatue_UpgradeInstalled`, `RescueStatue_OnePerMap`,
`RescueStatue_NoCharges`, `RescueStatue_Stage_Built`, `RescueStatue_Stage_Silver`,
`RescueStatue_Stage_Gold`, `RescueStatue_Stage_Jade`, `RescueStatue_Mode_Auto`,
`RescueStatue_Mode_Manual`, `RescueStatue_Command_Mode` (+`Desc`),
`RescueStatue_Command_Rescue` (+`Desc`), `RescueStatue_Command_ToggleSlaves` (+`Desc`),
`RescueStatue_Command_ToggleAnimals` (+`Desc`), `RescueStatue_Command_Upgrade` (+`Desc`),
`RescueStatue_Command_CancelUpgrade` (+`Desc`), the five `RescueStatue_Inspect_*` keys above.
