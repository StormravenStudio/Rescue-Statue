# Data Model: Rescue Statue

## RescueStatueExtension (DefModExtension on the statue ThingDef)

All tunable numbers live here (constitution III). Values are the approved ones (FR-018, FR-021).

| Field | Type | Value | Source |
|---|---|---|---|
| `checkIntervalTicks` | int | 250 (informational; the check runs on `TickRare`) | FR-007 |
| `healthThreshold` | float | 0.10 | FR-007 |
| `bleedOutHoursThreshold` | float | 2.0 | FR-007, Clarifications |
| `autoSkipRadius` | float | 2 (cells from the footprint) | FR-009 |
| `stages` | List&lt;RescueStatueStage&gt; | 4 entries, below | FR-018, FR-021, FR-024 |

### RescueStatueStage

| Index | `labelKey` | `maxCharges` | `cooldownDays` | `upgradeCost` (to reach this stage) | `texPath` |
|---|---|---|---|---|---|
| 0 | RescueStatue_Stage_Built | 2 | 3.0 | none (built) | Things/Building/RescueStatue/RescueStatue_Brown |
| 1 | RescueStatue_Stage_Silver | 3 | 2.5 | Silver × 500 | Things/Building/RescueStatue/RescueStatue_Silver |
| 2 | RescueStatue_Stage_Gold | 4 | 2.0 | Gold × 200 | Things/Building/RescueStatue/RescueStatue_Gold |
| 3 | RescueStatue_Stage_Jade | 5 | 1.5 | Jade × 200 | Things/Building/RescueStatue/RescueStatue_Jade |

`upgradeCost` is a `List<ThingDefCountClass>`, so a stage could cost more than one material
later. Validation: in `ConfigErrors()`, there must be at least one stage, maxCharges ≥ 1,
cooldownDays > 0, and stages 1 and up must have a non-empty cost.

## Building_RescueStatue (thingClass; : Building_Art, IThingHolder, INotifyHauledTo)

| Field | Type | Default on first spawn | Saved as | Notes |
|---|---|---|---|---|
| `stage` | int | 0 | `Scribe_Values` "stage" | 0–3. Clamp on load. |
| `charges` | int | stage 0 maxCharges (2) | "charges" | 0..MaxCharges. Clamp on load. |
| `rechargeTicks` | int | 0 | "rechargeTicks" | progress towards the next charge |
| `mode` | enum RescueMode {Auto, Manual} | Auto | "mode" | FR-013 |
| `rescueSlaves` | bool | true | "rescueSlaves" | toggle shown only with Ideology (FR-006) |
| `rescueAnimals` | bool | true | "rescueAnimals" | |
| `pendingStage` | int | -1 | "pendingStage" | -1 = no upgrade ordered. Otherwise `stage + 1`. |
| `innerContainer` | ThingOwner&lt;Thing&gt; | empty | `Scribe_Deep` "innerContainer" | delivered upgrade materials |
| `initialized` | bool | false | "initialized" | set in `SpawnSetup` when `!respawningAfterLoad && !initialized`, so the defaults apply only to a brand-new statue, not on reinstall |

Derived (not saved): `Ext` (the def's extension), `Stage` (`Ext.stages[stage]`),
`MaxCharges`, `CooldownTicks = (int)(Stage.cooldownDays * 60000)`,
`TicksToNextCharge = CooldownTicks - rechargeTicks`, `StillNeeded(ThingDef)` (pending stage
cost minus what's in `innerContainer`), and the cached stage graphics.

### Validation / invariants

- `0 <= charges <= MaxCharges`. `rechargeTicks == 0` whenever `charges == MaxCharges`.
- `pendingStage` is -1 or `stage + 1`, and never more than the last index.
- `innerContainer` only holds defs from the pending stage's cost, and is empty when `pendingStage == -1`.
- `innerContainer.CanAcceptAnyOf` / the WorkGiver never ask for more than `StillNeeded`.

## State transitions

```text
Charges
  rescue succeeded:  charges -= 1   (if it was at max, rechargeTicks starts at 0)
  TickRare, below max: rechargeTicks += 250
                      if rechargeTicks >= CooldownTicks: rechargeTicks -= CooldownTicks; charges += 1
                      if charges == MaxCharges: rechargeTicks = 0
  minified:          no ticks, so nothing changes

Mode
  Auto <-> Manual    (mode gizmo; the rescue gizmo is visible only in Manual)

Upgrade
  idle (pendingStage = -1)
    -- "Upgrade" gizmo (only if stage < last) -->  pending (pendingStage = stage + 1)
  pending
    -- a hauler delivers part of the cost -->       pending (innerContainer grows)
    -- full cost delivered (Notify_HauledTo / TickRare backstop) --> install:
           destroy innerContainer contents; stage = pendingStage; pendingStage = -1;
           charges = min(charges + 1, MaxCharges(new));   // +1 right away (FR-023)
           rechargeTicks kept;                            // carry-over (FR-023)
           if charges == MaxCharges: rechargeTicks = 0
           DirtyMapMesh                                   // new look (FR-024)
    -- "Cancel upgrade" gizmo -->                   idle, innerContainer dropped near the statue

Destroy / deconstruct
  innerContainer is always dropped near the statue (materials that were delivered but not installed).
  Deconstruct (DestroyMode.Deconstruct): also drops, for each installed stage 1..stage,
      GenMath.RoundRandom(cost.count * def.resourcesFractionWhenDeconstructed) of its material,
      next to the base game's normal refund of the base cost.
  Killed/other: the base game's behaviour only.
```

## RescueUtility (static, no state)

| Member | Purpose |
|---|---|
| `bool IsEligible(Pawn p, Building_RescueStatue s, bool manual)` | R4 + R5 rules. `manual == true` ignores the toggles, the bed rule and the skip radius. |
| `bool IsCloseToDeath(Pawn p, RescueStatueExtension ext)` | R6 |
| `bool IsInBed(Pawn p)` | R5 |
| `bool TryFindLandingCell(Building_RescueStatue s, out IntVec3 cell)` | R7 |
| `bool DoRescue(Building_RescueStatue s, Pawn p)` | R7 + R12. Returns true only when the pawn moved (the caller spends the charge). |
| `void CollectAutoTargets(Building_RescueStatue s, List<Pawn> into)` | eligible (auto) and close to death, sorted by health from lowest, then thingID |

## Entities from the spec, and where they live

| Spec entity | Implementation |
|---|---|
| Rescue Statue | `ThingDef RescueStatue` + `Building_RescueStatue` |
| Upgrade stage | `RescueStatueStage` entries in `RescueStatueExtension` |
| Eligible pawn | `RescueUtility.IsEligible` |
| Rescue | `RescueUtility.DoRescue` + the charge spent in `Building_RescueStatue.TrySpendChargeFor` |
