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
    /// Steps for change request C1 (FR-030): the charge wisps. No pixels are tested; the steps ask
    /// the statue which spots it draws wisps at (WispSpotIndices, which the drawing loops over) and
    /// run its draw path. Spot numbers: 0 far left, 1 upper left, 2 top centre, 3 upper right, 4 far right.
    /// All game access happens inside OnMain.
    /// </summary>
    [PickleSteps]
    public class WispSteps
    {
        private static readonly string[] SpotNames = { "far left", "upper left", "top centre", "upper right", "far right" };

        private static HashSet<int> ParseSpots(PickleContext ctx, string text)
        {
            var set = new HashSet<int>();
            foreach (string raw in (text ?? string.Empty).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string name = raw.Trim();
                int index = Array.FindIndex(SpotNames, n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
                ctx.Require(index >= 0, $"\"{name}\" is not a wisp spot; use {string.Join(", ", SpotNames)}");
                set.Add(index);
            }

            return set;
        }

        private static string Describe(IEnumerable<int> spots)
        {
            string text = string.Join(", ", spots.OrderBy(s => s).Select(s => s >= 0 && s < SpotNames.Length ? SpotNames[s] : $"#{s}"));
            return text.Length == 0 ? "none" : text;
        }

        /// <summary>Fails on a duplicate or out-of-range index; returns the set.</summary>
        private static HashSet<int> CheckedSet(PickleContext ctx, IEnumerable<int> spots, string what)
        {
            List<int> list = spots.ToList();
            ctx.Assert(list.Count == list.Distinct().Count(), $"{what} has a duplicate spot: {string.Join(", ", list)}");
            ctx.Assert(list.All(s => s >= 0 && s < WispSpots.SpotCount), $"{what} has a spot outside 0 to 4: {string.Join(", ", list)}");
            return new HashSet<int>(list);
        }

        // ====================================================================================
        // Defs (no save)
        // ====================================================================================

        [Then("the wisp spots for {int} ready charges are {string}")]
        public Task SpotsAre(PickleContext ctx, int count, string names)
        {
            return OnMain(() =>
            {
                HashSet<int> expected = ParseSpots(ctx, names);
                HashSet<int> actual = CheckedSet(ctx, WispSpots.SpotsFor(count), $"the spots for {count} ready charges");
                ctx.Assert(expected.SetEquals(actual),
                    $"expected the spots for {count} ready charges to be [{Describe(expected)}], they are [{Describe(actual)}]");
            });
        }

        [Then("the wisp spots for every count from 0 to 5 are symmetrical left to right")]
        public Task SpotsSymmetrical(PickleContext ctx)
        {
            return OnMain(() =>
            {
                for (int n = 0; n <= 5; n++)
                {
                    HashSet<int> set = CheckedSet(ctx, WispSpots.SpotsFor(n), $"the spots for {n} ready charges");
                    ctx.Assert(set.Contains(WispSpots.FarLeft) == set.Contains(WispSpots.FarRight)
                        && set.Contains(WispSpots.UpperLeft) == set.Contains(WispSpots.UpperRight),
                        $"the spots for {n} ready charges are not symmetrical: [{Describe(set)}]");
                }
            });
        }

        [Then("the wisp spots for {int} ready charges are the same as for {int}")]
        public Task SpotsSameAs(PickleContext ctx, int count, int other)
        {
            return OnMain(() =>
            {
                HashSet<int> a = CheckedSet(ctx, WispSpots.SpotsFor(count), $"the spots for {count} ready charges");
                HashSet<int> b = CheckedSet(ctx, WispSpots.SpotsFor(other), $"the spots for {other} ready charges");
                ctx.Assert(a.SetEquals(b), $"expected the spots for {count} ready charges [{Describe(a)}] to equal those for {other} [{Describe(b)}]");
            });
        }

        // ====================================================================================
        // Live (master save)
        // ====================================================================================

        [Then("the statue shows {int} wisps")]
        public Task ShowsWisps(PickleContext ctx, int count)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                ctx.Assert(statue.WispSpotIndices.Count == count,
                    $"expected {count} wisp(s), the statue shows {statue.WispSpotIndices.Count} [{Describe(statue.WispSpotIndices)}] (charges {statue.Charges} of {statue.MaxCharges})");
                ctx.Assert(statue.WispSpotIndices.Count == statue.Charges,
                    $"the wisp count {statue.WispSpotIndices.Count} differs from the ready charges {statue.Charges}");
            });
        }

        [Then("the statue shows no wisps")]
        public Task ShowsNoWisps(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                ctx.Assert(statue.WispSpotIndices.Count == 0,
                    $"expected no wisps, the statue shows {statue.WispSpotIndices.Count} [{Describe(statue.WispSpotIndices)}] (charges {statue.Charges} of {statue.MaxCharges})");
            });
        }

        [Then("the statue's wisps are at {string}")]
        public Task WispsAreAt(PickleContext ctx, string names)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                HashSet<int> expected = ParseSpots(ctx, names);
                HashSet<int> actual = CheckedSet(ctx, statue.WispSpotIndices, "the statue's wisps");
                ctx.Assert(expected.SetEquals(actual), $"expected wisps at [{Describe(expected)}], the statue shows [{Describe(actual)}] (charges {statue.Charges})");
                ctx.Assert(actual.SetEquals(WispSpots.SpotsFor(statue.Charges)),
                    $"the statue's wisps [{Describe(actual)}] differ from WispSpots.SpotsFor({statue.Charges})");
            });
        }

        [Then("the statue's wisps do not include {string}")]
        public Task WispsDoNotInclude(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                HashSet<int> spot = ParseSpots(ctx, name);
                ctx.Require(spot.Count == 1, $"give exactly one spot name, not \"{name}\"");
                ctx.Assert(!statue.WispSpotIndices.Contains(spot.First()), $"expected no wisp at \"{name}\", the statue shows [{Describe(statue.WispSpotIndices)}]");
            });
        }

        [Then("the packed-up statue shows no wisps")]
        public Task PackedUpShowsNoWisps(PickleContext ctx)
        {
            return OnMain(() =>
            {
                RequireMap(ctx);
                MinifiedThing minified = TestState.Of(ctx).StatueMinified;
                ctx.Require(minified != null, "the statue is not packed up in this scenario; add 'the statue is packed up' first");
                var inner = minified.InnerThing as Building_RescueStatue;
                ctx.Require(inner != null, "the packed-up thing does not hold a rescue statue");
                ctx.Assert(!inner.Spawned, "the statue inside the package is spawned");
                ctx.Assert(inner.WispSpotIndices.Count == 0, $"expected the packed-up statue to show no wisps, it shows [{Describe(inner.WispSpotIndices)}]");
                bool onMap = Find.CurrentMap.listerThings.AllThings.Any(t => t is Building_RescueStatue);
                ctx.Assert(!onMap, "a rescue statue is still standing on the map");
            });
        }

        [Then("the statue is drawn {int} times without errors")]
        public Task DrawnWithoutErrors(PickleContext ctx, int times)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                ctx.Require(times > 0, "the number of draws must be above 0");

                LogCapture.Start();
                Exception thrown = null;
                try
                {
                    for (int i = 0; i < times; i++)
                    {
                        statue.DrawNowAt(statue.DrawPos);
                    }
                }
                catch (Exception e)
                {
                    thrown = e;
                }
                finally
                {
                    List<string> failing = LogRule.Check(ctx, "wisp-draw", LogCapture.Stop());
                    ctx.Assert(failing.Count == 0, $"drawing the statue {times} times logged:\n" + string.Join("\n", failing.Take(10)));
                }

                ctx.Assert(thrown == null, $"drawing the statue threw: {thrown}");
            });
        }
    }
}
