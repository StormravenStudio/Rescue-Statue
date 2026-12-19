using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using Verse.AI;
using static RescueStatue.Steps.CommonSteps;

namespace RescueStatue.Steps
{
    /// <summary>
    /// Steps for User Story 1 (auto rescue) and the edge cases around a rescue: placing the statue,
    /// making downed pawns at a given health, running the auto check and ticking the statue, and
    /// checking where pawns landed, their condition, charges and messages.
    /// </summary>
    [PickleSteps]
    public class RescueSteps
    {
        // ====================================================================================
        // The statue
        // ====================================================================================

        [Given("a finished rescue statue stands at \\({int}, {int}\\)", TimeoutSeconds = 30)]
        public Task StatueStandsAt(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                IntVec3 cell = RequireCell(ctx, map, x, z);
                TestState state = TestState.Of(ctx);

                var statue = (Building_RescueStatue)ThingMaker.MakeThing(RescueStatueDefOf.RescueStatue, ThingDefOf.BlocksGranite);
                statue.SetFaction(Faction.OfPlayer);
                statue.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Normal, ArtGenerationContext.Colony);
                GenSpawn.Spawn(statue, cell, map, Rot4.North, WipeMode.Vanish);
                ctx.Require(statue.Spawned, $"the statue did not spawn at {DescribeCell(cell)}");

                state.Statue = statue;
                state.StatueId = statue.thingIDNumber;
                state.StatueCell = cell;

                // Each scenario starts with an empty message record and its own letter count.
                MessageRecorder.StartFresh();
                state.LetterCountAtStart = Find.LetterStack.LettersListForReading.Count;

                CellRect rect = statue.OccupiedRect();
                Log.Message($"{LogPrefix}statue {statue.ThingID} at {DescribeCell(cell)}, footprint {DescribeCell(rect.Min)} to {DescribeCell(rect.Max)}, "
                    + $"charges {statue.Charges}/{statue.MaxCharges}, mode {statue.Mode}");
            });
        }

        [When("the statue runs its auto check")]
        public Task StatueRunsAutoCheck(PickleContext ctx)
        {
            return OnMain(() => RequireStatue(ctx).DoAutoCheck());
        }

        [When("the statue is ticked for {int} ticks", TimeoutSeconds = 120)]
        public Task StatueIsTicked(PickleContext ctx, int ticks)
        {
            return OnMain(() =>
            {
                ctx.Require(ticks > 0 && ticks % GenTicks.TickRareInterval == 0, $"{ticks} ticks is not a whole number of rare ticks ({GenTicks.TickRareInterval} each)");
                Building_RescueStatue statue = RequireStatue(ctx);
                int rareTicks = ticks / GenTicks.TickRareInterval;
                for (int i = 0; i < rareTicks && statue.Spawned; i++)
                {
                    statue.TickRare();
                }
            });
        }

        [Given("the statue's charges are set to {int}")]
        public Task StatueChargesSet(PickleContext ctx, int charges)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                ctx.Require(charges >= 0 && charges <= statue.MaxCharges, $"the statue can hold 0 to {statue.MaxCharges} charges, not {charges}");
                statue.DebugSetCharges(charges);
            });
        }

        [Then("the statue has {int} of {int} charges")]
        public async Task StatueHasCharges(PickleContext ctx, int charges, int max)
        {
            string failure = await OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                return statue.Charges == charges && statue.MaxCharges == max
                    ? null
                    : $"expected {charges} of {max} charges, the statue has {statue.Charges} of {statue.MaxCharges} (recharge progress {statue.RechargeTicks} ticks)";
            });
            ctx.Assert(failure == null, failure);
        }

        // ====================================================================================
        // Making pawns
        // ====================================================================================

        [Given("a downed {word} {string} lies {int} cells east of the statue with {int}% health", TimeoutSeconds = 30)]
        public Task DownedPawn(PickleContext ctx, string type, string name, int cells, int percent)
            => MakeDownedPawn(ctx, type, name, cells, percent, TestBleeding.None);

        [Given("a downed {word} {string} lies {int} cells east of the statue with {int}% health and bleeding out in under 2 hours", TimeoutSeconds = 30)]
        public Task DownedPawnBleedingOut(PickleContext ctx, string type, string name, int cells, int percent)
            => MakeDownedPawn(ctx, type, name, cells, percent, TestBleeding.OutUnderTwoHours);

        [Given("a downed {word} {string} lies {int} cells east of the statue with {int}% health and bleeding slowly, more than 4 hours from death", TimeoutSeconds = 30)]
        public Task DownedPawnBleedingSlowly(PickleContext ctx, string type, string name, int cells, int percent)
            => MakeDownedPawn(ctx, type, name, cells, percent, TestBleeding.Slowly);

        // Below 10%: the helper can't reach exact values under about 8.3%, so these steps accept any
        // value under 10% (aiming at the top of that range so chains of "lower than" fit).

        [Given("a downed {word} {string} lies {int} cells east of the statue with health below 10%", TimeoutSeconds = 30)]
        public Task DownedPawnBelowTen(PickleContext ctx, string type, string name, int cells)
            => MakeDownedPawn(ctx, type, name, cells, null, (pawn, c) => TestPawns.MakeDownedBelowTen(c, pawn, TestBleeding.None, null, null));

        [Given("a downed {word} {string} lies {int} cells east of the statue with health below 10%, lower than {string}", TimeoutSeconds = 30)]
        public Task DownedPawnBelowTenLower(PickleContext ctx, string type, string name, int cells, string other)
            => MakeDownedPawn(ctx, type, name, cells, null, (pawn, c) =>
            {
                TestPawn reference = RequirePawn(c, other);
                c.Require(reference.Pawn != null && !reference.Pawn.Dead, $"\"{other}\" must be alive to compare health with");
                TestPawns.MakeDownedBelowTen(c, pawn, TestBleeding.None, reference.Pawn, other);
            });

        [Given("a downed {word} {string} lies {int} cells east of the statue with health below 10%, bleeding and with blood loss", TimeoutSeconds = 30)]
        public Task DownedPawnBelowTenWithBloodLoss(PickleContext ctx, string type, string name, int cells)
            => MakeDownedPawn(ctx, type, name, cells, null, (pawn, c) => TestPawns.MakeDownedBelowTen(c, pawn, TestBleeding.WithBloodLoss, null, null));

        [Given("a downed {word} {string} has collapsed on a {string} {int} cells east of the statue with health below 10%", TimeoutSeconds = 30)]
        public Task DownedPawnCollapsedOn(PickleContext ctx, string type, string name, string furniture, int cells)
            => MakeDownedPawn(ctx, type, name, cells, furniture, (pawn, c) => TestPawns.MakeDownedBelowTen(c, pawn, TestBleeding.None, null, null));

        [Given("a downed {word} {string} lies in a {string} {int} cells east of the statue with health below 10%", TimeoutSeconds = 30)]
        public Task DownedPawnLiesIn(PickleContext ctx, string type, string name, string furniture, int cells)
            => MakeDownedPawn(ctx, type, name, cells, furniture, (pawn, c) => TestPawns.MakeDownedBelowTen(c, pawn, TestBleeding.None, null, null), inBed: true);

        private static Task MakeDownedPawn(PickleContext ctx, string type, string name, int cells, int percent, TestBleeding bleeding)
            => MakeDownedPawn(ctx, type, name, cells, null, (pawn, c) => TestPawns.MakeDowned(c, pawn, percent, bleeding));

        private static async Task MakeDownedPawn(PickleContext ctx, string type, string name, int cells, string furniture, Action<Pawn, PickleContext> makeDowned, bool inBed = false)
        {
            string report = await OnMain(() =>
            {
                Map map = RequireMap(ctx);
                Building_RescueStatue statue = RequireStatue(ctx);
                TestState state = TestState.Of(ctx);
                ctx.Require(!state.Pawns.ContainsKey(name), $"a pawn called \"{name}\" already exists in this scenario");

                IntVec3 cell = CellEastOfStatue(ctx, statue, cells);
                Pawn pawn = TestPawns.Spawn(ctx, type, map, cell);
                if (furniture != null)
                {
                    ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(furniture);
                    ctx.Require(def != null && typeof(Building_Bed).IsAssignableFrom(def.thingClass), $"\"{furniture}\" is not a bed def");
                    Thing bed = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
                    GenSpawn.Spawn(bed, cell, map, Rot4.North);
                    ctx.Require(bed.Spawned, $"the {furniture} could not be placed at {DescribeCell(cell)}");
                }

                makeDowned(pawn, ctx);
                if (inBed)
                {
                    // Lying in the bed rather than on the ground beside it.
                    if (pawn.jobs != null)
                    {
                        pawn.jobs.posture = PawnPosture.LayingInBed;
                    }

                    // "In a bed" as the mod defines it (research R5): CurrentBed is set, or a Building_Bed covers the pawn's cell.
                    bool inBedByRule = RestUtility.CurrentBed(pawn) != null || pawn.Position.GetThingList(map).OfType<Building_Bed>().Any();
                    ctx.Require(inBedByRule, $"{DescribePawn(pawn)} is not in the {furniture} (no CurrentBed and no bed on {DescribeCell(pawn.Position)})");
                }

                ctx.Require(pawn.Spawned && pawn.Position == cell, $"{DescribePawn(pawn)} is no longer at {DescribeCell(cell)} after being downed");

                state.Pawns[name] = new TestPawn { Name = name, Pawn = pawn, Id = pawn.thingIDNumber, Origin = pawn.Position };
                string line = $"\"{name}\" = {type} {DescribePawn(pawn)}, bleeding {pawn.health.hediffSet.BleedRateTotal:0.###}/day, "
                    + $"death from blood loss in {HealthUtility.TicksUntilDeathDueToBloodLoss(pawn)} ticks; hediffs: {TestPawns.DescribeHediffs(pawn)}";
                Log.Message(LogPrefix + line);
                return line;
            });
            ctx.Attach("pawn-" + name, report);
        }

        [Given("a new colonist {string} stands {int} cells east of the statue", TimeoutSeconds = 30)]
        public Task NewColonistStands(PickleContext ctx, string name, int cells)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                Building_RescueStatue statue = RequireStatue(ctx);
                TestState state = TestState.Of(ctx);
                ctx.Require(!state.Pawns.ContainsKey(name), $"a pawn called \"{name}\" already exists in this scenario");

                IntVec3 cell = CellEastOfStatue(ctx, statue, cells);
                Pawn pawn = TestPawns.Spawn(ctx, "colonist", map, cell);
                ctx.Require(!pawn.Downed && !pawn.Dead, $"the new colonist {DescribePawn(pawn)} is not standing");
                state.Pawns[name] = new TestPawn { Name = name, Pawn = pawn, Id = pawn.thingIDNumber, Origin = pawn.Position };
                Log.Message($"{LogPrefix}\"{name}\" = standing colonist {DescribePawn(pawn)}");
            });
        }

        [When("the health of {string} drops to {int}%", TimeoutSeconds = 30)]
        public Task HealthDrops(PickleContext ctx, string name, int percent)
        {
            return OnMain(() =>
            {
                Pawn pawn = RequirePawn(ctx, name).Pawn;
                ctx.Require(!pawn.Dead && pawn.Spawned, $"\"{name}\" must be alive and on the map: {DescribePawn(pawn)}");
                float before = TestPawns.Health(pawn);
                ctx.Require(percent / 100f < before, $"\"{name}\" is at {before:P1}, so health can't drop to {percent}%");
                TestPawns.BringHealthTo(ctx, pawn, percent);
                ctx.Require(pawn.Downed, $"\"{name}\" is no longer downed: {DescribePawn(pawn)}");
                Log.Message($"{LogPrefix}\"{name}\" health {before:P1} -> {TestPawns.Health(pawn):P1}");
            });
        }

        [When("the health of {string} drops below 10%", TimeoutSeconds = 30)]
        public Task HealthDropsBelowTen(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = RequirePawn(ctx, name).Pawn;
                ctx.Require(!pawn.Dead && pawn.Spawned, $"\"{name}\" must be alive and on the map: {DescribePawn(pawn)}");
                float before = TestPawns.Health(pawn);
                ctx.Require(before >= 0.10f, $"\"{name}\" is already below 10% ({before:P1})");
                TestPawns.BringHealthBelowTen(ctx, pawn, null, null);
                ctx.Require(pawn.Downed, $"\"{name}\" is no longer downed: {DescribePawn(pawn)}");
                Log.Message($"{LogPrefix}\"{name}\" health {before:P1} -> {TestPawns.Health(pawn):P1}");
            });
        }

        [Given("{string} dies")]
        public Task PawnDies(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                TestPawn test = RequirePawn(ctx, name);
                Pawn pawn = test.Pawn;
                ctx.Require(!pawn.Dead && pawn.Spawned, $"\"{name}\" must be alive and on the map: {DescribePawn(pawn)}");
                pawn.Kill(null);
                ctx.Require(pawn.Dead && pawn.Corpse != null && pawn.Corpse.Spawned, $"\"{name}\" did not die leaving a corpse on the map");
                Log.Message($"{LogPrefix}\"{name}\" died; corpse at {DescribeCell(pawn.Corpse.Position)}");
            });
        }

        [Given("{string} picks up {string}")]
        public Task PicksUp(PickleContext ctx, string carrierName, string carriedName)
        {
            return OnMain(() =>
            {
                Pawn carrier = RequirePawn(ctx, carrierName).Pawn;
                Pawn carried = RequirePawn(ctx, carriedName).Pawn;
                ctx.Require(carrier.Spawned && !carrier.Downed && carrier.carryTracker != null, $"\"{carrierName}\" can't carry anything: {DescribePawn(carrier)}");
                ctx.Require(carried.Spawned, $"\"{carriedName}\" is not on the map: {DescribePawn(carried)}");
                // A carried thing must not be on the map: despawn first, as the vanilla carry job does.
                carried.DeSpawn();
                bool started = carrier.carryTracker.TryStartCarry(carried);
                ctx.Require(started && carrier.carryTracker.CarriedThing == carried && !carried.Spawned,
                    $"\"{carrierName}\" did not pick up \"{carriedName}\" (started={started}, carried thing={carrier.carryTracker.CarriedThing?.LabelShort ?? "none"}): {DescribePawn(carried)}");
            });
        }

        [When("{string} puts {string} down")]
        public Task PutsDown(PickleContext ctx, string carrierName, string carriedName)
        {
            return OnMain(() =>
            {
                Pawn carrier = RequirePawn(ctx, carrierName).Pawn;
                TestPawn carried = RequirePawn(ctx, carriedName);
                ctx.Require(carrier.carryTracker?.CarriedThing == carried.Pawn, $"\"{carrierName}\" is not carrying \"{carriedName}\"");
                carrier.carryTracker.TryDropCarriedThing(carrier.Position, ThingPlaceMode.Near, out Thing _);
                ctx.Require(carried.Pawn.Spawned, $"\"{carriedName}\" was not put down on the map: {DescribePawn(carried.Pawn)}");
                carried.Origin = carried.Pawn.Position;
                Log.Message($"{LogPrefix}\"{carrierName}\" put \"{carriedName}\" down at {DescribeCell(carried.Origin)}");
            });
        }

        // ====================================================================================
        // Crowding and walling in the statue
        // ====================================================================================

        [Given("every cell touching the statue has a standing colony animal on it", TimeoutSeconds = 30)]
        public Task AnimalsOnEveryTouchingCell(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                Building_RescueStatue statue = RequireStatue(ctx);
                foreach (IntVec3 c in CellsTouching(statue))
                {
                    Pawn animal = TestPawns.Spawn(ctx, "colony-animal", map, c);
                    ctx.Require(!animal.Downed, $"the animal at {DescribeCell(c)} is not standing");
                }
            });
        }

        [Given("walls fill every cell touching the statue")]
        public Task WallsEverywhere(PickleContext ctx)
        {
            return OnMain(() => BuildWalls(ctx, null));
        }

        [Given("walls fill every cell touching the statue except \\({int}, {int}\\)")]
        public Task WallsExcept(PickleContext ctx, int x, int z)
        {
            return OnMain(() => BuildWalls(ctx, new IntVec3(x, 0, z)));
        }

        private static void BuildWalls(PickleContext ctx, IntVec3? gap)
        {
            Map map = RequireMap(ctx);
            Building_RescueStatue statue = RequireStatue(ctx);
            List<IntVec3> cells = CellsTouching(statue);
            if (gap.HasValue)
            {
                ctx.Require(cells.Contains(gap.Value), $"{DescribeCell(gap.Value)} does not touch the statue");
            }

            foreach (IntVec3 c in cells)
            {
                if (gap.HasValue && c == gap.Value)
                {
                    continue;
                }

                Thing wall = ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.BlocksGranite);
                wall.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(wall, c, map, WipeMode.Vanish);
                ctx.Require(!c.Standable(map), $"the wall at {DescribeCell(c)} did not block the cell");
            }
        }

        // ====================================================================================
        // Where pawns are
        // ====================================================================================

        [Then("{string} is next to the statue")]
        public Task PawnIsNextToStatue(PickleContext ctx, string name)
        {
            return CheckPawn(ctx, name, (statue, test) =>
            {
                Pawn p = test.Pawn;
                return IsAliveOnMap(p) && CellsTouching(statue).Contains(p.Position)
                    ? null
                    : $"\"{name}\" should be on one of the 12 cells touching the statue; {DescribePawn(p)}";
            });
        }

        [Then("{string} is not next to the statue")]
        public Task PawnIsNotNextToStatue(PickleContext ctx, string name)
        {
            return CheckPawn(ctx, name, (statue, test) =>
            {
                Pawn p = test.Pawn;
                return !(IsAliveOnMap(p) && CellsTouching(statue).Contains(p.Position))
                    ? null
                    : $"\"{name}\" should not be next to the statue; {DescribePawn(p)}";
            });
        }

        [Then("{string} has not moved")]
        public Task PawnHasNotMoved(PickleContext ctx, string name)
        {
            return CheckPawn(ctx, name, (statue, test) =>
            {
                Pawn p = test.Pawn;
                return IsAliveOnMap(p) && p.Position == test.Origin
                    ? null
                    : $"\"{name}\" should still be at {DescribeCell(test.Origin)}; {DescribePawn(p)}";
            });
        }

        [Then("the corpse of {string} has not moved")]
        public Task CorpseHasNotMoved(PickleContext ctx, string name)
        {
            return CheckPawn(ctx, name, (statue, test) =>
            {
                Corpse corpse = test.Pawn.Corpse;
                return test.Pawn.Dead && corpse != null && corpse.Spawned && corpse.Position == test.Origin
                    ? null
                    : $"the corpse of \"{name}\" should still be at {DescribeCell(test.Origin)}; "
                        + (corpse == null ? "there is no corpse" : $"corpse spawned {corpse.Spawned} at {DescribeCell(corpse.PositionHeld)}");
            });
        }

        [Then("{string} is at \\({int}, {int}\\)")]
        public Task PawnIsAt(PickleContext ctx, string name, int x, int z)
        {
            return CheckPawn(ctx, name, (statue, test) =>
            {
                Pawn p = test.Pawn;
                var cell = new IntVec3(x, 0, z);
                return IsAliveOnMap(p) && p.Position == cell
                    ? null
                    : $"\"{name}\" should be at {DescribeCell(cell)}; {DescribePawn(p)}";
            });
        }

        [Then("{string} lies on a free standable cell next to the statue")]
        public Task PawnOnFreeCellNextToStatue(PickleContext ctx, string name)
        {
            return CheckPawn(ctx, name, (statue, test) => FreeCellProblem(statue, test, 1));
        }

        [Then("{string} lies on a free standable cell 2 cells from the statue")]
        public Task PawnOnFreeCellTwoFromStatue(PickleContext ctx, string name)
        {
            return CheckPawn(ctx, name, (statue, test) => FreeCellProblem(statue, test, 2));
        }

        /// <summary>Null when the pawn is alive on an in-bounds, standable cell exactly
        /// <paramref name="distance"/> cells from the footprint, shares it with no other pawn, and the
        /// cell can be walked to from a standable cell next to the statue.</summary>
        private static string FreeCellProblem(Building_RescueStatue statue, TestPawn test, int distance)
        {
            Pawn p = test.Pawn;
            if (!IsAliveOnMap(p))
            {
                return $"\"{test.Name}\" is not alive on the map; {DescribePawn(p)}";
            }

            Map map = statue.Map;
            IntVec3 c = p.Position;
            int actual = RescueUtility.DistanceToFootprint(statue.OccupiedRect(), c);
            List<Pawn> others = c.GetThingList(map).OfType<Pawn>().Where(o => o != p).ToList();
            bool reachable = CellsTouching(statue).Any(start => start.InBounds(map) && start.Standable(map)
                && map.reachability.CanReach(start, c, PathEndMode.OnCell, TraverseParms.For(TraverseMode.PassDoors)));

            var problems = new List<string>();
            if (actual != distance)
            {
                problems.Add($"is {actual} cell(s) from the statue, not {distance}");
            }

            if (!c.InBounds(map) || !c.Standable(map))
            {
                problems.Add("the cell is not standable");
            }

            if (others.Count > 0)
            {
                problems.Add("shares the cell with " + string.Join(", ", others.Select(DescribePawn)));
            }

            if (!reachable)
            {
                problems.Add("the cell can't be walked to from the statue");
            }

            return problems.Count == 0 ? null : $"\"{test.Name}\" at {DescribeCell(c)}: {string.Join("; ", problems)}";
        }

        // ====================================================================================
        // Pawn state
        // ====================================================================================

        [Then("{string} is still downed")]
        public Task PawnIsStillDowned(PickleContext ctx, string name)
        {
            return CheckPawn(ctx, name, (statue, test) =>
                !test.Pawn.Dead && test.Pawn.Downed ? null : $"\"{name}\" should still be downed; {DescribePawn(test.Pawn)}");
        }

        [Then("{string} is still bleeding")]
        public Task PawnIsStillBleeding(PickleContext ctx, string name)
        {
            return CheckPawn(ctx, name, (statue, test) =>
                !test.Pawn.Dead && test.Pawn.health.hediffSet.BleedRateTotal > 0f
                    ? null
                    : $"\"{name}\" should still be bleeding; {DescribePawn(test.Pawn)}; hediffs: {TestPawns.DescribeHediffs(test.Pawn)}");
        }

        [Given("I note the condition of {string}")]
        public Task NoteCondition(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                TestPawn test = RequirePawn(ctx, name);
                TestState.Of(ctx).Conditions[name] = DescribeCondition(test.Pawn);
            });
        }

        [Then("the condition of {string} is unchanged")]
        public async Task ConditionUnchanged(PickleContext ctx, string name)
        {
            string failure = await OnMain(() =>
            {
                TestPawn test = RequirePawn(ctx, name);
                ctx.Require(TestState.Of(ctx).Conditions.TryGetValue(name, out string before), $"the condition of \"{name}\" was never noted; add 'I note the condition of \"{name}\"' first");
                string after = DescribeCondition(test.Pawn);
                return before == after ? null : $"the condition of \"{name}\" changed.\nBefore:\n{before}\nAfter:\n{after}\nDifferences:\n{Differences(before, after)}";
            });
            ctx.Assert(failure == null, failure);
        }

        /// <summary>Everything a rescue must not change, one line per item, in a stable order: every
        /// hediff (def, part, severity, bleed rate, tended), overall health, downed, every need
        /// level, equipment, apparel and inventory (def, count, hit points).</summary>
        private static string DescribeCondition(Pawn p)
        {
            var lines = new List<string>
            {
                $"dead: {p.Dead}",
                $"downed: {!p.Dead && p.Downed}",
                $"overall health: {p.health.summaryHealth.SummaryHealthPercent:0.000000}",
            };

            var hediffs = new List<string>();
            foreach (Hediff h in p.health.hediffSet.hediffs)
            {
                hediffs.Add($"hediff: {h.def.defName} on {(h.Part == null ? "whole body" : h.Part.def.defName + "#" + h.Part.Index)}, "
                    + $"severity {h.Severity:0.000000}, bleed rate {h.BleedRate:0.000000}, tended {h.IsTended()}");
            }

            hediffs.Sort(StringComparer.Ordinal);
            lines.AddRange(hediffs);

            var needs = new List<string>();
            if (p.needs != null)
            {
                foreach (Need n in p.needs.AllNeeds)
                {
                    needs.Add($"need: {n.def.defName} {n.CurLevel:0.000000}");
                }
            }

            needs.Sort(StringComparer.Ordinal);
            lines.AddRange(needs);

            var gear = new List<string>();
            if (p.equipment != null)
            {
                gear.AddRange(p.equipment.AllEquipmentListForReading.Select(t => "equipment: " + DescribeThing(t)));
            }

            if (p.apparel != null)
            {
                gear.AddRange(p.apparel.WornApparel.Select(t => "apparel: " + DescribeThing(t)));
            }

            if (p.inventory != null)
            {
                gear.AddRange(p.inventory.innerContainer.Select(t => "inventory: " + DescribeThing(t)));
            }

            gear.Sort(StringComparer.Ordinal);
            lines.AddRange(gear);
            return string.Join("\n", lines);
        }

        private static string DescribeThing(Thing t) => $"{t.def.defName}{(t.Stuff != null ? " of " + t.Stuff.defName : "")} x{t.stackCount}, hit points {t.HitPoints}";

        private static string Differences(string before, string after)
        {
            var a = new HashSet<string>(before.Split('\n'));
            var b = new HashSet<string>(after.Split('\n'));
            var sb = new StringBuilder();
            foreach (string line in a.Where(l => !b.Contains(l)))
            {
                sb.AppendLine("- " + line);
            }

            foreach (string line in b.Where(l => !a.Contains(l)))
            {
                sb.AppendLine("+ " + line);
            }

            return sb.ToString();
        }

        // ====================================================================================
        // Messages and letters
        // ====================================================================================

        [Then("a rescue message naming {string} was posted")]
        public async Task RescueMessagePosted(PickleContext ctx, string name)
        {
            string failure = await OnMain(() =>
            {
                Pawn p = RequirePawn(ctx, name).Pawn;
                string expected = "RescueStatue_Rescued".Translate(p.LabelShort).Resolve();
                bool found = MessageRecorder.Messages.Any(m => m.Text == expected
                    && m.Def == MessageTypeDefOf.PositiveEvent
                    && m.LookTargets != null && m.LookTargets.targets.Any(t => t.Thing == p));
                return found ? null : $"no positive message \"{expected}\" pointing at \"{name}\" was posted; messages: {DescribeMessages()}";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("no rescue message was posted")]
        public async Task NoRescueMessage(PickleContext ctx)
        {
            string failure = await OnMain(() =>
            {
                RequireStatue(ctx);
                const string Marker = "\u0001";
                string template = "RescueStatue_Rescued".Translate(Marker).Resolve();
                int at = template.IndexOf(Marker, StringComparison.Ordinal);
                ctx.Require(at >= 0, $"the rescue message text \"{template}\" has no place for the pawn's name");
                string prefix = template.Substring(0, at);
                string suffix = template.Substring(at + Marker.Length);
                List<RecordedMessage> rescues = MessageRecorder.Messages
                    .Where(m => m.Text != null && m.Text.StartsWith(prefix, StringComparison.Ordinal) && m.Text.EndsWith(suffix, StringComparison.Ordinal))
                    .ToList();
                return rescues.Count == 0 ? null : $"{rescues.Count} rescue message(s) were posted: " + string.Join(" | ", rescues.Select(m => m.Text));
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("no letter was sent")]
        public async Task NoLetterSent(PickleContext ctx)
        {
            string failure = await OnMain(() =>
            {
                RequireStatue(ctx);
                TestState state = TestState.Of(ctx);
                List<Letter> letters = Find.LetterStack.LettersListForReading;
                return letters.Count == state.LetterCountAtStart
                    ? null
                    : $"{letters.Count - state.LetterCountAtStart} letter(s) arrived since the statue was placed: "
                        + string.Join(" | ", letters.Skip(state.LetterCountAtStart).Select(l => l.Label.Resolve()));
            });
            ctx.Assert(failure == null, failure);
        }

        private static string DescribeMessages()
        {
            IReadOnlyList<RecordedMessage> all = MessageRecorder.Messages;
            return all.Count == 0 ? "none" : string.Join(" | ", all.Select(m => $"[{m.Def?.defName ?? "?"}] {m.Text}"));
        }

        // ====================================================================================
        // Helpers
        // ====================================================================================

        private static bool IsAliveOnMap(Pawn p) => p != null && !p.Dead && p.Spawned;

        /// <summary>Runs a check on the main thread with the statue and the named pawn; the check
        /// returns null when it passes, or the failure message.</summary>
        private static async Task CheckPawn(PickleContext ctx, string name, Func<Building_RescueStatue, TestPawn, string> check)
        {
            string failure = await OnMain(() => check(RequireStatue(ctx), RequirePawn(ctx, name)));
            ctx.Assert(failure == null, failure);
        }
    }
}
