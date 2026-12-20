using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using RimWorld.Planet;
using Verse;
using static RescueStatue.Steps.CommonSteps;

namespace RescueStatue.Steps
{
    /// <summary>
    /// Steps for change request C4 (FR-029): the statue can't be sold to any trader and no trader
    /// stocks it. "Can't be sold" uses the game's own TradeUtility.PlayerSellableNow against a real
    /// trader, after a control (a stack of Steel) proves the trader would buy something. A trade
    /// window is not opened; that is manual (M22 to M27). Details: qa-report.md, "C4 coverage and new steps".
    ///
    /// Threading: every step does all of its game access inside OnMain.
    /// </summary>
    [PickleSteps]
    public class TradeSteps
    {
        private const int StockRuns = 20;

        // ====================================================================================
        // Can't be sold
        // ====================================================================================

        [Then("the statue can't be sold to the {string} trader")]
        public Task InstalledCantBeSold(PickleContext ctx, string kind)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                CheckCantBeSold(ctx, statue, kind, "the installed statue");
            });
        }

        [Then("the packed-up statue can't be sold to the {string} trader")]
        public Task PackedUpCantBeSold(PickleContext ctx, string kind)
        {
            return OnMain(() =>
            {
                RequireMap(ctx);
                MinifiedThing minified = TestState.Of(ctx).StatueMinified;
                ctx.Require(minified != null, "the statue is not packed up in this scenario; add 'the statue is packed up' first");
                CheckCantBeSold(ctx, minified, kind, "the packed-up statue");
            });
        }

        private static void CheckCantBeSold(PickleContext ctx, Thing thing, string kind, string what)
        {
            ctx.Require(kind == "orbital" || kind == "caravan", $"\"{kind}\" is not a kind of trader; use \"orbital\" or \"caravan\"");
            ThingDef steel = ThingDefOf.Steel;

            ITrader trader = null;
            TraderKindDef traderKind = null;
            bool madeShip = false;
            try
            {
                if (kind == "orbital")
                {
                    traderKind = DefDatabase<TraderKindDef>.AllDefsListForReading.FirstOrDefault(k => k.orbital && k.WillTrade(steel));
                    ctx.Require(traderKind != null, "no orbital trader kind will trade Steel, so there is no control to prove the trader works");
                    trader = new TradeShip(traderKind);
                    madeShip = true;
                }
                else
                {
                    Settlement settlement = Find.WorldObjects.Settlements.FirstOrDefault(s =>
                        s.Faction != null && !s.Faction.IsPlayer && !s.Faction.HostileTo(Faction.OfPlayer)
                        && s.TraderKind != null && s.TraderKind.WillTrade(steel));
                    ctx.Require(settlement != null, "no friendly world settlement has a trader kind that trades Steel, so no caravan trader can be made");
                    trader = settlement;
                    traderKind = settlement.TraderKind;
                }

                Thing control = ThingMaker.MakeThing(steel);
                control.stackCount = 10;
                try
                {
                    ctx.Require(TradeUtility.PlayerSellableNow(control, trader),
                        $"control failed: the {kind} trader ({traderKind.defName}) would not buy 10 Steel, so a \"can't be sold\" result would mean nothing");
                }
                finally
                {
                    control.Destroy();
                }

                ctx.Assert(!TradeUtility.PlayerSellableNow(thing, trader),
                    $"expected {what} ({thing.LabelCap}) not to be sellable to the {kind} trader ({traderKind.defName}); PlayerSellableNow says it is");
                ctx.Assert(!TradeUtility.EverPlayerSellable(thing.GetInnerIfMinified().def),
                    $"expected EverPlayerSellable({thing.GetInnerIfMinified().def.defName}) to be false; it is true");
            }
            finally
            {
                if (madeShip && trader is TradeShip ship)
                {
                    ship.GetDirectlyHeldThings().ClearAndDestroyContents();
                }
            }
        }

        // ====================================================================================
        // Value and wealth
        // ====================================================================================

        [Then("the statue's market value is above 0 silver")]
        public Task MarketValueAbove0(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                float value = statue.GetStatValue(StatDefOf.MarketValue);
                ctx.Assert(value > 0f, $"expected the statue's market value to be above 0 silver; it is {value}");
            });
        }

        [Then("the map's building wealth includes the statue's market value")]
        public Task BuildingWealthIncludesStatue(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                Building_RescueStatue statue = RequireStatue(ctx);
                float value = statue.GetStatValue(StatDefOf.MarketValue);
                map.wealthWatcher.ForceRecount();
                float wealth = map.wealthWatcher.WealthBuildings;
                ctx.Attach("building-wealth", $"statue market value {value:F1}; map building wealth after recount {wealth:F1}");
                ctx.Assert(wealth >= value - 1f,
                    $"expected the map's building wealth ({wealth:F1}) to include the statue's market value ({value:F1})");
            });
        }

        // ====================================================================================
        // Stock
        // ====================================================================================

        [Then("generating the stock of every trader kind 20 times never produces a rescue statue", TimeoutSeconds = 600)]
        public Task StockNeverHasStatue(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                ThingDef statueDef = DefDatabase<ThingDef>.GetNamedSilentFail("RescueStatue");
                ctx.Require(statueDef != null, "there is no ThingDef \"RescueStatue\"");

                int ran = 0, skipped = 0, made = 0;
                var failures = new List<string>();
                var skippedNames = new List<string>();
                foreach (TraderKindDef kind in DefDatabase<TraderKindDef>.AllDefsListForReading)
                {
                    foreach (StockGenerator gen in kind.stockGenerators ?? new List<StockGenerator>())
                    {
                        if (gen == null)
                        {
                            skippedNames.Add($"{kind.defName} has a null generator entry");
                            skipped++;
                            continue;
                        }

                        for (int i = 0; i < StockRuns; i++)
                        {
                            List<Thing> things;
                            try
                            {
                                things = gen.GenerateThings(map.Tile, null).ToList();
                            }
                            catch (Exception ex)
                            {
                                skipped++;
                                skippedNames.Add($"{kind.defName}'s {gen.GetType().Name} ({ex.GetType().Name}: {ex.Message})");
                                break;
                            }

                            ran++;
                            made += things.Count;
                            foreach (Thing t in things)
                            {
                                if (t != null && t.GetInnerIfMinified().def == statueDef)
                                {
                                    failures.Add($"{kind.defName}'s {gen.GetType().Name} made a rescue statue");
                                }

                                t?.Destroy();
                            }
                        }
                    }
                }

                ctx.Attach("stock-runs", $"{ran} generator run(s) made {made} thing(s); {skipped} generator(s) skipped because they threw" + (skippedNames.Count == 0 ? "" : ": " + string.Join("; ", skippedNames)));
                ctx.Require(ran > 0, "no stock generator ran, so this check would pass for nothing");
                ctx.Assert(failures.Count == 0, "expected no trader stock to include a rescue statue; " + string.Join("; ", failures.Distinct()));
            });
        }
    }
}
