using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static RescueStatue.Steps.CommonSteps;

namespace RescueStatue.Steps
{
    /// <summary>
    /// Steps for User Story 5 (charges and recharging) that RescueSteps, ManualSteps and BuildSteps
    /// don't already cover: cooldown, recharge progress, and reinstalling a packed-up statue.
    /// All game access happens inside OnMain.
    /// </summary>
    [PickleSteps]
    public class ChargeSteps
    {
        [Then("the statue's cooldown is {int} ticks")]
        public async Task CooldownIs(PickleContext ctx, int ticks)
        {
            string failure = await OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                return statue.CooldownTicks == ticks ? null : $"expected a cooldown of {ticks} ticks, the statue has {statue.CooldownTicks}";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue's recharge progress is {int} ticks")]
        public async Task RechargeProgressIs(PickleContext ctx, int ticks)
        {
            string failure = await OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                return statue.RechargeTicks == ticks
                    ? null
                    : $"expected recharge progress of {ticks} ticks, the statue has {statue.RechargeTicks} (charges {statue.Charges} of {statue.MaxCharges})";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue's recharge progress is between {int} and {int} ticks")]
        public async Task RechargeProgressBetween(PickleContext ctx, int min, int max)
        {
            string failure = await OnMain(() =>
            {
                ctx.Require(min <= max, $"the range is empty: {min} is more than {max}");
                Building_RescueStatue statue = RequireStatue(ctx);
                int value = statue.RechargeTicks;
                return value >= min && value <= max
                    ? null
                    : $"expected recharge progress between {min} and {max} ticks, the statue has {value} (charges {statue.Charges} of {statue.MaxCharges})";
            });
            ctx.Assert(failure == null, failure);
        }

        [When("the packed-up statue is reinstalled at \\({int}, {int}\\)", TimeoutSeconds = 30)]
        public Task Reinstalled(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                IntVec3 cell = RequireCell(ctx, map, x, z);
                TestState state = TestState.Of(ctx);
                MinifiedThing minified = state.StatueMinified;
                ctx.Require(minified != null, "the statue is not packed up; add 'the statue is packed up' first");

                var statue = minified.InnerThing as Building_RescueStatue;
                ctx.Require(statue != null, "the packed-up thing does not hold a rescue statue");

                // Take the statue out of its package untouched, then put it on the map: its state is
                // whatever it was when it was packed up.
                minified.GetDirectlyHeldThings().Remove(statue);
                if (!minified.Destroyed)
                {
                    minified.Destroy(DestroyMode.Vanish);
                }

                GenSpawn.Spawn(statue, cell, map, Rot4.North, WipeMode.Vanish);
                ctx.Require(statue.Spawned && statue.Position == cell, $"the statue was not reinstalled at {DescribeCell(cell)}");

                state.Statue = statue;
                state.StatueId = statue.thingIDNumber;
                state.StatueCell = cell;
                state.StatueMinified = null;
            });
        }
    }
}
