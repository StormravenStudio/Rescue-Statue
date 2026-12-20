using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using UnityEngine;
using Verse;
using static RescueStatue.Steps.CommonSteps;

namespace RescueStatue.Steps
{
    /// <summary>
    /// Steps for User Story 6 (upgrading the statue): ordering upgrades, delivering materials,
    /// checking what is still needed, materials on the ground, deconstructing and destroying.
    /// All game access happens inside OnMain.
    /// </summary>
    [PickleSteps]
    public class UpgradeSteps
    {
        private static readonly string[] StageNames = { "built", "silver", "gold", "jade" };

        /// <summary>How far from the statue's footprint dropped materials may lie and still count as "near".</summary>
        private const int NearRadius = 3;

        // ====================================================================================
        // Helpers (main thread only)
        // ====================================================================================

        private static int StageIndex(PickleContext ctx, string name)
        {
            int index = Array.IndexOf(StageNames, (name ?? string.Empty).Trim().ToLowerInvariant());
            ctx.Require(index >= 0, $"unknown stage \"{name}\"; use {string.Join(", ", StageNames)}");
            return index;
        }

        private static ThingDef RequireThingDef(PickleContext ctx, string defName)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            ctx.Require(def != null, $"there is no thing def called \"{defName}\"");
            return def;
        }

        /// <summary>Puts the material straight into the statue's container, in stacks the container can hold, then
        /// tells the statue what a hauler would (Notify_HauledTo), never TickRare.</summary>
        private static void Deliver(PickleContext ctx, Building_RescueStatue statue, ThingDef def, int count)
        {
            ctx.Require(statue.PendingStage != -1, "no upgrade is pending, so nothing can be delivered; press the Upgrade button first");
            ctx.Require(count > 0, "the amount delivered must be above 0");
            ThingOwner container = statue.GetDirectlyHeldThings();
            int left = count;
            Thing last = null;
            while (left > 0)
            {
                Thing stack = ThingMaker.MakeThing(def);
                stack.stackCount = Mathf.Min(left, def.stackLimit);
                left -= stack.stackCount;
                int added = stack.stackCount;
                last = stack;
                bool taken = container.TryAdd(stack, true);
                ctx.Require(taken || stack.Destroyed, $"the statue's container did not take {added} {def.defName}");
            }

            statue.Notify_HauledTo(null, last, count);
        }

        private static int CountNearStatueSpot(PickleContext ctx, ThingDef def)
        {
            Map map = RequireMap(ctx);
            TestState state = TestState.Of(ctx);
            ctx.Require(state.StatueCell.IsValid, "the statue's spot is unknown; add 'a finished rescue statue stands at (100, 100)' first");
            CellRect footprint = GenAdj.OccupiedRect(state.StatueCell, Rot4.North, RescueStatueDefOf.RescueStatue.size);
            CellRect near = footprint.ExpandedBy(NearRadius);
            int total = 0;
            foreach (Thing t in map.listerThings.ThingsOfDef(def))
            {
                if (t.Spawned && near.Contains(t.Position))
                {
                    total += t.stackCount;
                }
            }

            return total;
        }

        // ====================================================================================
        // Upgrade button
        // ====================================================================================

        private static string ButtonText(PickleContext ctx)
        {
            Gizmo g = ManualSteps.FindButton(ctx, RequireStatue(ctx), "Upgrade");
            ctx.Require(g is Command, $"the statue does not show the \"Upgrade\" button");
            var c = (Command)g;
            return (c.defaultLabel + " | " + c.defaultDesc).ToLowerInvariant();
        }

        [Then("the statue's Upgrade button offers {string}")]
        public async Task UpgradeButtonOffers(PickleContext ctx, string text)
        {
            string failure = await OnMain(() =>
            {
                string actual = ButtonText(ctx);
                return actual.Contains(text.ToLowerInvariant()) ? null : $"expected the Upgrade button to offer \"{text}\"; it says: {actual}";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue's Upgrade button does not mention {string}")]
        public async Task UpgradeButtonDoesNotMention(PickleContext ctx, string text)
        {
            string failure = await OnMain(() =>
            {
                string actual = ButtonText(ctx);
                return actual.Contains(text.ToLowerInvariant()) ? $"the Upgrade button should not mention \"{text}\"; it says: {actual}" : null;
            });
            ctx.Assert(failure == null, failure);
        }

        // ====================================================================================
        // Ordering and delivering
        // ====================================================================================

        [Given("the statue has been upgraded to {string}")]
        public Task UpgradedTo(PickleContext ctx, string stageName)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                int target = StageIndex(ctx, stageName);
                ctx.Require(statue.Stage <= target, $"the statue is already at stage {statue.Stage}, past \"{stageName}\"");
                RescueStatueExtension ext = statue.Ext;
                while (statue.Stage < target)
                {
                    int next = statue.Stage + 1;
                    statue.OrderUpgrade();
                    ctx.Require(statue.PendingStage == next, $"ordering the upgrade to stage {next} did not set it pending (pending {statue.PendingStage})");
                    foreach (ThingDefCountClass cost in ext.stages[next].upgradeCost)
                    {
                        Deliver(ctx, statue, cost.thingDef, cost.count);
                    }

                    ctx.Require(statue.Stage == next - 1 && statue.MaterialsDelivered, $"the statue should still be at stage {next - 1} with all materials delivered, before the work");
                    statue.DoUpgradeWork(statue.UpgradeWorkLeft);
                    ctx.Require(statue.Stage == next, $"the statue did not reach stage {next} after its full cost was delivered and the work done");
                }
            });
        }

        [When("{int} {string} is delivered to the statue")]
        public Task Delivered(PickleContext ctx, int count, string material)
        {
            return OnMain(() => Deliver(ctx, RequireStatue(ctx), RequireThingDef(ctx, material), count));
        }

        [Then("the statue still needs {int} {string}")]
        public async Task StillNeeds(PickleContext ctx, int count, string material)
        {
            string failure = await OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                int actual = statue.StillNeeded(RequireThingDef(ctx, material));
                return actual == count ? null : $"expected the statue to still need {count} {material}; it needs {actual}";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue has the {string} upgrade pending")]
        public async Task HasUpgradePending(PickleContext ctx, string stageName)
        {
            string failure = await OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                int expected = StageIndex(ctx, stageName);
                return statue.PendingStage == expected ? null : $"expected the \"{stageName}\" upgrade (stage {expected}) pending; pending stage is {statue.PendingStage}";
            });
            ctx.Assert(failure == null, failure);
        }

        // ====================================================================================
        // Materials on the ground, and hauling by colonists
        // ====================================================================================

        [Given("{int} {string} lie on the ground at \\({int}, {int}\\)", TimeoutSeconds = 30)]
        public Task LieOnGroundAt(PickleContext ctx, int count, string material, int x, int z)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                IntVec3 cell = RequireCell(ctx, map, x, z);
                ThingDef def = RequireThingDef(ctx, material);
                int left = count;
                while (left > 0)
                {
                    Thing stack = ThingMaker.MakeThing(def);
                    stack.stackCount = Mathf.Min(left, def.stackLimit);
                    left -= stack.stackCount;
                    bool placed = GenPlace.TryPlaceThing(stack, cell, map, ThingPlaceMode.Near);
                    ctx.Require(placed && (stack.Spawned || stack.Destroyed), $"{def.defName} could not be placed near {DescribeCell(cell)}");
                    if (stack.Spawned)
                    {
                        stack.SetForbidden(false, false);
                    }
                }
            });
        }

        [When("I let the game run until the statue reaches the {string} stage, at most {int} ticks", TimeoutSeconds = 900)]
        public async Task RunUntilStage(PickleContext ctx, string stageName, int maxTicks)
        {
            int target = await OnMain(() =>
            {
                RequireStatue(ctx);
                ctx.Require(maxTicks > 0, "the tick limit must be above 0");
                return StageIndex(ctx, stageName);
            });
            int ticksRun = 0;
            while (true)
            {
                int ran = ticksRun;
                bool done = await OnMain(() =>
                {
                    Building_RescueStatue statue = RequireStatue(ctx);
                    int chunk = 0;
                    while (statue.Stage < target && ran + chunk < maxTicks && chunk < 60)
                    {
                        Find.TickManager.DoSingleTick();
                        chunk++;
                    }

                    ticksRun = ran + chunk;
                    return statue.Stage >= target || ticksRun >= maxTicks;
                });

                if (done)
                {
                    break;
                }

                await ctx.WaitFrames(1);
            }

            string report = await OnMain(() => $"ran {ticksRun} ticks; statue stage {RequireStatue(ctx).Stage}, pending {RequireStatue(ctx).PendingStage}");
            ctx.Attach("upgrade-wait", report);
        }

        [Then("{int} {string} lie on the ground near the statue's spot")]
        public async Task LieNearSpot(PickleContext ctx, int count, string material)
        {
            string failure = await OnMain(() =>
            {
                int actual = CountNearStatueSpot(ctx, RequireThingDef(ctx, material));
                return actual == count ? null : $"expected {count} {material} on the ground near the statue's spot; found {actual}";
            });
            ctx.Assert(failure == null, failure);
        }

        // ====================================================================================
        // Deconstruct and destroy
        // ====================================================================================

        [When("the statue is deconstructed", TimeoutSeconds = 30)]
        public Task Deconstructed(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                statue.Destroy(DestroyMode.Deconstruct);
                ctx.Require(statue.Destroyed, "the statue was not destroyed by deconstructing");
            });
        }

        [When("the statue is destroyed", TimeoutSeconds = 30)]
        public Task Destroyed(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                statue.Destroy(DestroyMode.KillFinalize);
                ctx.Require(statue.Destroyed, "the statue was not destroyed");
            });
        }

        [Then("the {string} left near the statue's spot is the deconstruct share of {int}")]
        public async Task DeconstructShare(PickleContext ctx, string material, int total)
        {
            string failure = await OnMain(() =>
            {
                float fraction = RescueStatueDefOf.RescueStatue.resourcesFractionWhenDeconstructed;
                int expected = Mathf.RoundToInt(total * fraction);
                int actual = CountNearStatueSpot(ctx, RequireThingDef(ctx, material));
                return Math.Abs(actual - expected) <= 1
                    ? null
                    : $"expected about {expected} {material} ({total} x {fraction}) near the statue's spot, within 1; found {actual}";
            });
            ctx.Assert(failure == null, failure);
        }
    }
}
