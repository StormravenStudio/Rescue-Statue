using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static RescueStatue.Steps.CommonSteps;

namespace RescueStatue.Steps
{
    /// <summary>
    /// Steps for User Story 4 (building the statue): who can make it, the one-per-map placement rule,
    /// and the state of a brand-new statue. The recipe itself (users, research, skill, cost) is checked
    /// by DefSteps. All game access happens inside OnMain.
    /// </summary>
    [PickleSteps]
    public class BuildSteps
    {
        private const string StatueDefName = "RescueStatue";
        private static readonly string[] StageNames = { "built", "silver", "gold", "jade" };

        // ====================================================================================
        // Who can make the statue
        // ====================================================================================

        [Given("a new colonist {string} with Artistic {int} stands {int} cells east of the statue", TimeoutSeconds = 30)]
        public Task NewColonistWithArtistic(PickleContext ctx, string name, int artistic, int cells)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                Building_RescueStatue statue = RequireStatue(ctx);
                TestState state = TestState.Of(ctx);
                ctx.Require(!state.Pawns.ContainsKey(name), $"a pawn called \"{name}\" already exists in this scenario");

                IntVec3 cell = CellEastOfStatue(ctx, statue, cells);

                // A colonist whose backstory rules out Artistic work can't be given a level, so make another.
                Pawn pawn = null;
                for (int attempt = 0; attempt < 30; attempt++)
                {
                    Pawn candidate = TestPawns.Spawn(ctx, "colonist", map, cell);
                    if (candidate.skills != null && !candidate.skills.GetSkill(SkillDefOf.Artistic).TotallyDisabled)
                    {
                        pawn = candidate;
                        break;
                    }

                    candidate.Destroy();
                }

                ctx.Require(pawn != null, "could not generate a colonist who is able to do Artistic work");
                pawn.skills.GetSkill(SkillDefOf.Artistic).Level = artistic;
                ctx.Require(pawn.skills.GetSkill(SkillDefOf.Artistic).Level == artistic, $"{DescribePawn(pawn)} did not get Artistic {artistic}");

                state.Pawns[name] = new TestPawn { Name = name, Pawn = pawn, Id = pawn.thingIDNumber, Origin = pawn.Position };
                Log.Message($"{LogPrefix}\"{name}\" = standing colonist {DescribePawn(pawn)} with Artistic {artistic}");
            });
        }

        [Then("{string} can't make the rescue statue")]
        public async Task CannotMake(PickleContext ctx, string name)
        {
            string failure = await OnMain(() =>
            {
                Pawn pawn = RequirePawn(ctx, name).Pawn;
                RecipeDef bill = TheBill(ctx);
                return bill.PawnSatisfiesSkillRequirements(pawn)
                    ? $"\"{name}\" should not be able to make the rescue statue (Artistic {pawn.skills.GetSkill(SkillDefOf.Artistic).Level}), but the bill accepts them"
                    : null;
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("{string} can make the rescue statue")]
        public async Task CanMake(PickleContext ctx, string name)
        {
            string failure = await OnMain(() =>
            {
                Pawn pawn = RequirePawn(ctx, name).Pawn;
                RecipeDef bill = TheBill(ctx);
                return bill.PawnSatisfiesSkillRequirements(pawn)
                    ? null
                    : $"\"{name}\" should be able to make the rescue statue (Artistic {pawn.skills.GetSkill(SkillDefOf.Artistic).Level}), but the bill refuses them";
            });
            ctx.Assert(failure == null, failure);
        }

        // ====================================================================================
        // One per map
        // ====================================================================================

        [Then("placing a new rescue statue at \\({int}, {int}\\) is refused with the one-per-map message")]
        public async Task PlacingIsRefused(PickleContext ctx, int x, int z)
        {
            string failure = await OnMain(() =>
            {
                Map map = RequireMap(ctx);
                IntVec3 cell = RequireCell(ctx, map, x, z);
                return CheckRefused(StatueDef(ctx), cell, map, null, null, "a new statue");
            });
            ctx.Assert(failure == null, failure);
        }

        [Given("a packed-up second rescue statue lies at \\({int}, {int}\\)")]
        public Task SecondStatueLies(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                IntVec3 cell = RequireCell(ctx, map, x, z);
                ThingDef def = StatueDef(ctx);
                TestState state = TestState.Of(ctx);
                ctx.Require(state.SecondStatueMinified == null, "this scenario already has a packed-up second statue");

                Thing second = ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def));
                MinifiedThing minified = MinifyUtility.MakeMinified(second);
                ctx.Require(minified != null, "the second statue could not be packed up (is the def minifiable?)");
                if (!minified.Spawned)
                {
                    GenSpawn.Spawn(minified, cell, map);
                }
                else if (minified.Position != cell)
                {
                    minified.Position = cell;
                }

                ctx.Require(minified.Spawned && minified.Position == cell, $"the packed-up second statue is not at {DescribeCell(cell)}");
                state.SecondStatueMinified = minified;
            });
        }

        [Then("installing the packed-up second statue at \\({int}, {int}\\) is refused with the one-per-map message")]
        public async Task InstallingSecondIsRefused(PickleContext ctx, int x, int z)
        {
            string failure = await OnMain(() =>
            {
                Map map = RequireMap(ctx);
                IntVec3 cell = RequireCell(ctx, map, x, z);
                MinifiedThing minified = TestState.Of(ctx).SecondStatueMinified;
                ctx.Require(minified != null, "there is no packed-up second statue in this scenario; add 'a packed-up second rescue statue lies at (x, z)' first");
                Thing inner = minified.InnerThing;
                return CheckRefused(inner.def, cell, map, null, inner, "installing the packed-up second statue");
            });
            ctx.Assert(failure == null, failure);
        }

        [Given("the statue is packed up")]
        public Task StatueIsPackedUp(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                TestState state = TestState.Of(ctx);
                IntVec3 cell = statue.Position;
                Map map = statue.Map;

                MinifiedThing minified = MinifyUtility.MakeMinified(statue);
                ctx.Require(minified != null, "the statue could not be packed up (is the def minifiable?)");
                if (!minified.Spawned)
                {
                    GenSpawn.Spawn(minified, cell, map);
                }

                ctx.Require(minified.Spawned && !statue.Spawned && minified.InnerThing == statue,
                    $"packing up did not leave a spawned minified statue holding the statue (minified spawned: {minified.Spawned}, statue spawned: {statue.Spawned})");
                state.StatueMinified = minified;
                state.StatueCell = cell;
            });
        }

        [Given("an install blueprint for the packed-up statue is placed at \\({int}, {int}\\)")]
        public Task InstallBlueprintPlaced(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                IntVec3 cell = RequireCell(ctx, map, x, z);
                MinifiedThing minified = TestState.Of(ctx).StatueMinified;
                ctx.Require(minified != null, "the statue is not packed up; add 'the statue is packed up' first");
                Blueprint_Install blueprint = GenConstruct.PlaceBlueprintForInstall(minified, cell, map, Rot4.North, Faction.OfPlayer);
                ctx.Require(blueprint != null && blueprint.Spawned, $"the install blueprint was not placed at {DescribeCell(cell)}");
            });
        }

        [Then("moving the statue to \\({int}, {int}\\) is allowed")]
        public async Task MovingIsAllowed(PickleContext ctx, int x, int z)
        {
            string failure = await OnMain(() =>
            {
                Map map = RequireMap(ctx);
                IntVec3 cell = RequireCell(ctx, map, x, z);
                Building_RescueStatue statue = RequireStatue(ctx);
                AcceptanceReport report = Worker(ctx).AllowsPlacing(statue.def, cell, Rot4.North, map, statue, statue);
                return report.Accepted ? null : $"moving the statue to {DescribeCell(cell)} should be allowed; it was refused: {report.Reason}";
            });
            ctx.Assert(failure == null, failure);
        }

        private static string CheckRefused(ThingDef def, IntVec3 cell, Map map, Thing ignore, Thing thing, string what)
        {
            PlaceWorker_OnePerMap worker = new PlaceWorker_OnePerMap();
            AcceptanceReport report = worker.AllowsPlacing(def, cell, Rot4.North, map, ignore, thing);
            if (report.Accepted)
            {
                return $"{what} at {DescribeCell(cell)} should be refused (one statue per map), but it was allowed";
            }

            string expected = "RescueStatue_OnePerMap".Translate().ToString();
            return report.Reason == expected
                ? null
                : $"{what} at {DescribeCell(cell)} was refused with \"{report.Reason}\"; expected the one-per-map message \"{expected}\"";
        }

        private static PlaceWorker_OnePerMap Worker(PickleContext ctx)
        {
            ctx.Require(StatueDef(ctx).placeWorkers != null && StatueDef(ctx).placeWorkers.Contains(typeof(PlaceWorker_OnePerMap)),
                "the statue def does not list PlaceWorker_OnePerMap");
            return new PlaceWorker_OnePerMap();
        }

        // ====================================================================================
        // A new statue's state
        // ====================================================================================

        [Then("the statue is at the {string} stage")]
        public async Task StatueIsAtStage(PickleContext ctx, string stageName)
        {
            string failure = await OnMain(() =>
            {
                int expected = Array.IndexOf(StageNames, (stageName ?? string.Empty).ToLowerInvariant());
                ctx.Require(expected >= 0, $"unknown stage \"{stageName}\"; use {string.Join(", ", StageNames)}");
                Building_RescueStatue statue = RequireStatue(ctx);
                return statue.Stage == expected ? null : $"expected the statue at the \"{stageName}\" stage ({expected}); it is at stage {statue.Stage}";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue's slave toggle is on")]
        public Task SlaveToggleOn(PickleContext ctx) => CheckToggle(ctx, true, true);

        [Then("the statue's slave toggle is off")]
        public Task SlaveToggleOff(PickleContext ctx) => CheckToggle(ctx, true, false);

        [Then("the statue's animal toggle is on")]
        public Task AnimalToggleOn(PickleContext ctx) => CheckToggle(ctx, false, true);

        [Then("the statue's animal toggle is off")]
        public Task AnimalToggleOff(PickleContext ctx) => CheckToggle(ctx, false, false);

        private static async Task CheckToggle(PickleContext ctx, bool slaves, bool expected)
        {
            string failure = await OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                bool actual = slaves ? statue.RescueSlaves : statue.RescueAnimals;
                string which = slaves ? "slave" : "animal";
                return actual == expected ? null : $"expected the statue's {which} toggle {(expected ? "on" : "off")}; it is {(actual ? "on" : "off")}";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue has no upgrade pending")]
        public async Task NoUpgradePending(PickleContext ctx)
        {
            string failure = await OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                return statue.PendingStage == -1 ? null : $"expected no upgrade pending; the statue is waiting to reach stage {statue.PendingStage}";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue is drawn with the {string} texture")]
        public async Task StatueDrawnWithTexture(PickleContext ctx, string texture)
        {
            string failure = await OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                Graphic graphic = statue.Graphic;
                string path = graphic?.data?.texPath ?? graphic?.path;
                if (path == null)
                {
                    return "the statue has no graphic";
                }

                string name = path.Substring(path.LastIndexOf('/') + 1);
                return name == texture ? null : $"expected the statue drawn with \"{texture}\"; its graphic is \"{path}\"";
            });
            ctx.Assert(failure == null, failure);
        }

        // ====================================================================================
        // Lookups
        // ====================================================================================

        private static ThingDef StatueDef(PickleContext ctx)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(StatueDefName);
            ctx.Require(def != null, $"there is no ThingDef \"{StatueDefName}\"");
            return def;
        }

        private static RecipeDef TheBill(PickleContext ctx)
        {
            ThingDef statue = StatueDef(ctx);
            List<RecipeDef> bills = DefDatabase<RecipeDef>.AllDefsListForReading.Where(r => r.ProducedThingDef == statue).ToList();
            ctx.Assert(bills.Count == 1, $"expected exactly one recipe that makes {statue.defName}; found {bills.Count}");
            return bills[0];
        }
    }
}
