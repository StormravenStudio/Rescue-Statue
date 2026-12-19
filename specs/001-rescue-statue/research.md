# Research: Rescue Statue

Phase 0 of the plan. Each entry is a decision, the reason for it, and the alternatives we
turned down. API names were checked against the RimWorld 1.7 reference assembly
(`Krafs.Rimworld.Ref` 1.7.4984-unstable) and the game's own `Data/Core/Defs` on 2026-12-18.
The developer should still confirm signatures when compiling.

## R1. Building base and recipe

- **Decision**: the ThingDef uses `ParentName="SculptureBase"` (vanilla `Buildings_Art.xml`),
  with `thingClass` = `RescueStatue.Building_RescueStatue` (a subclass of `Building_Art`),
  `size` (2,2), `stuffCategories` Stony only, `costStuffCount` 500, and `costList` Silver 500
  and Jade 50. In `recipeMaker`: no `researchPrerequisite`, and
  `skillRequirements` Artistic 7. The inherited `recipeUsers` (TableSculpting),
  `unfinishedThingDef` (UnfinishedSculpture) and `workSkill` Artistic stay. `minifiedDef`
  MinifiedThing is inherited, so the product is a minified statue that the player places,
  like any sculpture.
- **Overrides on the parent**:
  - `<building><paintable>false</paintable></building>`, because the look comes from the stage.
  - `<thingSetMakerTags Inherit="False" />` and `<tradeTags Inherit="False" />`, so the statue
    never shows up as a quest reward or in a trader's stock. The PRD says it is crafted; a
    bought statue would get around the cost and the Artistic 7 requirement.
  - The `comps` list keeps CompQuality, CompArt and the meditation focus, and drops
    `CompProperties_Styleable`, because an Ideology style would swap the graphic. Use
    `Inherit="False"` and re-list the ones we keep.
  - Add `<tickerType>Rare</tickerType>`.
  - `size` (2,2) was confirmed in the scenario review. Vanilla's large sculpture is 1×1 with
    a 3×3 draw size; ours is truly 2×2, with a draw size of about (2.6,2.6) so the tree
    overhangs a little.
- **Rationale**: we inherit the sculptor's table bill, quality, beauty, minifying, the art
  tab and art enjoyment for free. That's what the PRD asks for: "made like a sculpture".
- **Alternatives**: a standalone ThingDef with a hand-written RecipeDef. That's more XML and
  easy to get out of step with vanilla sculptures; rejected.
- **"500 stone (any kind)"**: `stuffCategories` Stony with `costStuffCount` 500 means 500
  blocks of one stone type, as the spec assumes. Our stage graphic ignores stuff colour (R8).

## R2. Where the state lives

- **Decision**: all state is on `Building_RescueStatue`. That's the stage, charges, recharge
  progress, mode, both toggles, the upgrade in progress, and a `ThingOwner<Thing>` of
  delivered materials. It is saved in `ExposeData`.
- **Rationale**: the vanilla `HaulToContainer` job (R9) needs the target *thing* to be an
  `IThingHolder`, and the graphic override has to be on the thing anyway. A separate ThingComp
  would split the state across two objects for no gain. A minified building keeps its inner
  thing, fields included, so FR-025 holds when the statue is uninstalled and reinstalled.
- **Alternatives**: a ThingComp plus a thin building. That's the more "modular" option, but
  vanilla's haul and graphic hooks look at the thing, so rejected. A MapComponent registry:
  not needed, because one-per-map is checked at placement (R11).

## R3. Ticking and recharge

- **Decision**: `tickerType` Rare. `TickRare()` runs every 250 ticks, as FR-007 asks.
  1. Recharge: if `charges < MaxCharges`, add 250 to `rechargeTicks`. When
     `rechargeTicks >= CooldownTicks`, take `CooldownTicks` off it and add one charge. When
     charges reach the maximum, set `rechargeTicks` to 0 (FR-019, scenario 5.3: nothing
     builds up).
  2. Auto check: only when mode is Auto, `charges > 0`, and there's no rescue to do yet.
- **Unspawned (minified) statues don't tick**, so the cooldown pauses while packed up, as
  the edge case says.
- **Upgrade carry-over (FR-023, scenario 6.7)**: `rechargeTicks` is kept as it is. If it is
  already at or over the new, shorter cooldown, the next `TickRare` turns it into a charge
  (one at most per tick).
- **Cooldown ticks** = `cooldownDays × GenDate.TicksPerDay` (60000), from the stage table.
- **Alternatives**: a timestamp (`Find.TickManager.TicksGame` of the last charge). That makes
  "pause while minified" and "carry over on upgrade" harder to get right; rejected.

## R4. Who is eligible (FR-004, FR-005, FR-008)

- **Decision**: `RescueUtility.IsEligible(Pawn p, Building_RescueStatue s, bool manual)`
  checks, in this order:
  1. `p != null && !p.Dead && p.Spawned && p.Map == s.Map && p.Downed`. `Spawned` is false
     for a pawn who is carried, in a transport pod, cryptosleep casket or caravan, or held
     in any container, so "lying on the map only" comes for free (edge case: carried pawns).
  2. The pawn's kind:
     - **Colonist**: `p.IsFreeNonSlaveColonist`. Quest lodgers count as guests, so
       `p.IsQuestLodger()` is excluded.
     - **Slave**: `ModsConfig.IdeologyActive && p.IsSlaveOfColony`.
     - **Colony animal**: `p.RaceProps.Animal && p.Faction == Faction.OfPlayer`.
     - Anything else (prisoners, guests, other factions, wild animals, corpses) is not
       eligible.
     - Note: `IsColonist` is true for some slaves, so use the slave check first and the
       free-colonist check for colonists.
  3. Auto mode only: skip slaves if the slave toggle is off, animals if the animal toggle is
     off, pawns within 2 cells of the footprint (FR-009), and pawns in a bed (R5).
- **Literal reading, flagged to the owner**: the approved list is "colonists, slaves, colony
  animals". So **colony mechanoids** (Biotech, `IsColonyMech`) and **ghouls/mutants**
  (Anomaly, `IsMutant`) are **not eligible**. Neither shows up in the PRD or in the
  customer's answers. This adds nothing and keeps to the scope she approved. If she wants
  them later, it's a one-line change and a question for her.
- **Alternatives**: `pawn.Faction == OfPlayer` for everyone. That pulls in mechs and ghouls,
  which goes past the approved scope; rejected.

## R5. "In a bed" (FR-009, User Story 3 scenario 9)

- **Decision**: a pawn is in a bed when `RestUtility.CurrentBed(p) != null`, **or** there is
  a `Building_Bed` among the things on `p.Position`. Every "bed" the customer listed is a
  `Building_Bed`: beds, hospital beds, sleeping spots, animal beds, animal sleeping spots.
- **Rationale**: `CurrentBed` only returns a bed when the pawn's posture is "in bed", for
  example after a doctor has carried them there. A pawn who collapses on a sleeping spot is
  lying on the ground in game terms, but the customer said "anything that counts as a bed".
  So we skip a pawn lying on any bed's cell too, which never pulls a patient out of the
  hospital.
- **Alternatives**: `CurrentBed` only. That misses the collapse-onto-a-bed case; rejected.

## R6. Close to death (FR-007)

- **Decision**: `IsCloseToDeath(p)` returns
  `p.health.summaryHealth.SummaryHealthPercent <= 0.10f`
  `|| (p.health.hediffSet.BleedRateTotal > 0f && HealthUtility.TicksUntilDeathDueToBloodLoss(p) < 2 * GenDate.TicksPerHour)`
  (2 × 2500 = 5000 ticks). Both thresholds (0.10 and 2 hours) are fields on
  `RescueStatueExtension`.
- **Rationale**: these are exactly the "Health" figure on the Health tab and the game's own
  "death in …" estimate that the customer confirmed.
- **Order when charges are short**: sort by `SummaryHealthPercent` from lowest to highest,
  then by thingID so ties always break the same way (deterministic for tests).

## R7. The move (FR-014, FR-015, FR-017)

- **Decision**: `DoRescue(statue, pawn)`:
  1. Find the landing cell (below). If there isn't one, return false: no charge spent, no message.
  2. `pawn.pather?.StopDead()`, `pawn.Position = cell`, `pawn.Notify_Teleported(endCurrentJob: true, resetTweenedPos: true)`.
  3. Spend one charge. If the statue was at its maximum, `rechargeTicks` starts from 0.
  4. Flash, sound and message (R12).
- **Nothing else** is touched: no DeSpawn/Spawn, which could drop the pawn's carried thing or
  reset parts of their state, and no hediff calls. SC-003 checks that the hediffs are the
  same before and after.
- **Landing cell**:
  1. Take the cells touching the 2×2 footprint (`GenAdj.CellsAdjacent8Way(statue)`). Keep
     those that are in bounds, standable, not fogged, and have no other pawn on them. Pick
     one at random.
  2. If there are none, search outward from the statue with `GenRadial.RadialCellsAround`
     (radius up to about 30) for the first cell that passes the same test **and** that
     `map.reachability.CanReach(<cell next to statue>, c, PathEndMode.OnCell, TraverseParms.For(TraverseMode.PassDoors))`
     can reach.
  3. If there's still nothing, there's no rescue.
- **Alternatives**: `CellFinder.TryFindRandomReachableNearbyCell`. It's random rather than
  nearest, and the PRD says "nearest"; rejected for the fallback.

## R8. Four looks (FR-024)

- **Decision**: `Building_RescueStatue` overrides `Graphic`. It returns one graphic per stage,
  built lazily the first time it's drawn (on the main thread):
  `GraphicDatabase.Get<Graphic_Single>(stage.texPath, ShaderDatabase.Cutout, def.graphicData.drawSize, Color.white)`.
  It's cached per stage. When the stage changes, `DirtyMapMesh(Map)` redraws it.
- **Rationale**: the colour is white, so the stone type doesn't tint the tree. The look is
  set by the stage only, as the spec's Assumptions say. A minified statue draws its inner
  thing's graphic, so the stored item shows the right stage too.
- **Textures**: four original PNGs (brown tree, silver tree, silver with gold lines, silver
  with gold lines and green swirls), about 256×256, made for this mod. No assets from other
  mods.

## R9. Hauling upgrade materials (FR-022)

- **Decision**: use vanilla's container hauling, the same way the Biotech subcore scanner
  does it:
  - `Building_RescueStatue : Building_Art, IThingHolder, INotifyHauledTo`, with a
    `ThingOwner<Thing> innerContainer`.
  - `WorkGiver_HaulToRescueStatue : WorkGiver_Scanner`, defined in a WorkGiverDef under the
    `Hauling` work type. `PotentialWorkThingsGlobal` returns the statues on the map with an
    upgrade pending. `HasJobOnThing` checks that the statue isn't forbidden or burning and
    that something is still needed. `JobOnThing` finds the closest reachable,
    non-forbidden stack of the needed material
    (`GenClosest.ClosestThingReachable` with `ThingRequest.ForDef(material)`) and returns
    `JobMaker.MakeJob(JobDefOf.HaulToContainer, stack, statue)` with
    `count = min(stillNeeded, stack.stackCount)`.
  - `Notify_HauledTo(...)` (and a check in `TickRare` as a backstop) installs the upgrade
    once `innerContainer` holds the full cost. Installing destroys the delivered materials.
  - Several haulers: "still needed" takes off amounts already on the way, using
    `ThingOwner`/`IHaulEnroute` support where 1.7 offers it
    (`GetSpaceRemainingWithEnroute` exists). If that doesn't fit, one hauler at a time
    (a reservation on the statue) is fine.
- **Cancel**: `innerContainer.TryDropAll(InteractionCell or Position, Map, ThingPlaceMode.Near)`
  drops what was delivered and clears the pending upgrade.
- **Fallback**: if `JobDriver_HaulToContainer` won't take our building in 1.7, write a small
  `JobDriver_HaulToRescueStatue` (go to the stack, pick it up, carry it to the statue, put it
  in the container). The plan allows this. Tasks should try vanilla first.
- **Alternatives**: `CompRefuelable` with a fuel filter. It can't take three different
  materials in order, and it shows a fuel bar; rejected. Turning the upgrade into a
  construction Frame: that would replace the building and lose its state; rejected.

## R10. Harmony

- **Decision**: no patches in v1. `RescueStatueMod` (`[StaticConstructorOnStartup]`) creates
  `new Harmony("daraynlb.rescuestatue")` and calls `PatchAll()`, which finds nothing for
  now. Harmony stays a hard dependency, as the PRD and About.xml say.
- **Rationale**: constitution II. Every behaviour here has a vanilla extension point.
- **Alternatives**: patching `Pawn_HealthTracker` to react the moment a pawn goes down. The
  spec settled on the 250-tick check, so there's no need.

## R11. One per map (FR-002)

- **Decision**: `PlaceWorker_OnePerMap.AllowsPlacing(...)` refuses placement when the map
  already has a statue (`map.listerThings.ThingsOfDef(def)`), or an install blueprint for
  one (`ThingRequestGroup.Blueprint`, a `Blueprint_Install` whose `ThingToInstall.def` is our
  def), other than `thingToIgnore` (the statue being moved). It returns
  `"RescueStatue_OnePerMap".Translate()`.
- Reinstalling the same statue somewhere else on the same map is allowed, because it is the
  thing being ignored.
- Only player placement is blocked. Dev-mode spawning isn't, which is fine for tests.

## R12. Flash, sound, message (FR-016)

- **Decision**: at the landing cell, `FleckMaker.Static(cell, map, FleckDefOf.ExplosionFlash, 3f)`
  plus `FleckMaker.ThrowLightningGlow(cell.ToVector3Shifted(), map, 2f)`, and one core
  SoundDef played at the cell (the developer picks a core-only sound that fits). Nothing at
  the spot the pawn left. Message:
  `Messages.Message("RescueStatue_Rescued".Translate(pawn.LabelShort), new LookTargets(pawn), MessageTypeDefOf.PositiveEvent)`.
  No letter.
- **Rule**: only Core defs, so nothing breaks without Royalty. The skip flecks belong to
  Royalty.

## R13. Combat Extended (PRD section 7)

- **Finding**: CE leaves vanilla `Pawn.Downed`, `summaryHealth.SummaryHealthPercent` and the
  bleeding hediffs in place (it changes armour, ballistics and some injury maths). Our tests
  use only those. **Decision**: no CE-specific code in v1. There's a manual check (M8 in
  quickstart.md) to run with CE loaded if the owner has it; otherwise it goes on the
  follow-up list. CE isn't required for v1 to work (spec Assumptions).

## R14. Testing approach

- **Decision**: Pickle scenarios on a fixture save (Pickle can't start a new colony). The
  steps project lives in `Pickle/Steps/`, builds to `Pickle/Assemblies/`, and does all game
  access inside `OnMain(...)`, following `_studio/templates/pickle-steps/README.md`. Test
  hooks are in contracts/test-hooks.md. The tests set state directly (put a statue on the
  map, down a pawn, set health, advance ticks) instead of waiting on raids.
- **Fixture**: one small colony with a sculptor's table, 3 colonists (one with Artistic 7 or
  more, one with less), a colony animal, open ground, and no Ideology slaves needed. The
  steps generate slaves when Ideology is active. The owner saves it once with Pickle's
  **Save fixture** button. When the tests first need it, that's a `waiting-owner` stop
  (studio rules, step 8).
