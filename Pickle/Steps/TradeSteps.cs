using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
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

        // ====================================================================================
        // Can't be sold, with another mod interfering (C4 compat)
        // ====================================================================================

        [Then("with another mod forcing the statue's tradeability to {string}, the statue can't be sold to the {string} trader")]
        public Task ForcedTradeabilityInstalled(PickleContext ctx, string tradeability, string kind)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                WithForcedTradeability(ctx, tradeability, () => CheckCantBeSold(ctx, statue, kind, "the installed statue"));
            });
        }

        [Then("with another mod forcing the statue's tradeability to {string}, the packed-up statue can't be sold to the {string} trader")]
        public Task ForcedTradeabilityPackedUp(PickleContext ctx, string tradeability, string kind)
        {
            return OnMain(() =>
            {
                RequireMap(ctx);
                MinifiedThing minified = TestState.Of(ctx).StatueMinified;
                ctx.Require(minified != null, "the statue is not packed up in this scenario; add 'the statue is packed up' first");
                WithForcedTradeability(ctx, tradeability, () => CheckCantBeSold(ctx, minified, kind, "the packed-up statue"));
            });
        }

        private static void WithForcedTradeability(PickleContext ctx, string tradeability, Action check)
        {
            ctx.Require(Enum.TryParse(tradeability, false, out Tradeability forced) && Enum.IsDefined(typeof(Tradeability), forced),
                $"\"{tradeability}\" is not a Tradeability; use one of {string.Join(", ", Enum.GetNames(typeof(Tradeability)))}");
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail("RescueStatue");
            ctx.Require(def != null, "there is no ThingDef \"RescueStatue\"");

            Tradeability saved = def.tradeability;
            try
            {
                def.tradeability = forced;
                ctx.Require(def.tradeability == forced, $"could not set the statue's tradeability to {forced}");
                ctx.Assert(!TradeUtility.EverPlayerSellable(def),
                    $"expected EverPlayerSellable(RescueStatue) to be false with tradeability forced to {forced}; it is true");
                check();
            }
            finally
            {
                def.tradeability = saved;
            }
        }

        [Then("with another mod's postfix forcing PlayerSellableNow to true, the statue can't be sold to the {string} trader")]
        public Task FakePostfixInstalled(PickleContext ctx, string kind)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                WithFakeSellablePostfix(ctx, kind, () => CheckCantBeSold(ctx, statue, kind, "the installed statue"));
            });
        }

        [Then("with another mod's postfix forcing PlayerSellableNow to true, the packed-up statue can't be sold to the {string} trader")]
        public Task FakePostfixPackedUp(PickleContext ctx, string kind)
        {
            return OnMain(() =>
            {
                RequireMap(ctx);
                MinifiedThing minified = TestState.Of(ctx).StatueMinified;
                ctx.Require(minified != null, "the statue is not packed up in this scenario; add 'the statue is packed up' first");
                WithFakeSellablePostfix(ctx, kind, () => CheckCantBeSold(ctx, minified, kind, "the packed-up statue"));
            });
        }

        private const string FakeSellableId = "rescuestatue.pickle-steps.fake-sellable";

        private static void FakeSellablePostfix(ref bool __result)
        {
            __result = true;
        }

        private static void WithFakeSellablePostfix(PickleContext ctx, string kind, Action check)
        {
            ctx.Require(kind == "orbital" || kind == "caravan", $"\"{kind}\" is not a kind of trader; use \"orbital\" or \"caravan\"");

            // A normally-unsellable control thing, to prove the fake patch is live.
            Thing control = null;
            foreach (ThingDef d in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (d.category != ThingCategory.Item || d.tradeability != Tradeability.None || d.MadeFromStuff
                    || d.IsCorpse || d.race != null || d.thingClass == null || d.defName == "RescueStatue")
                {
                    continue;
                }

                try
                {
                    control = ThingMaker.MakeThing(d);
                    break;
                }
                catch (Exception)
                {
                    control = null;
                }
            }

            ctx.Require(control != null, "no item def with tradeability None could be made, so there is no control to prove the fake patch is live");

            var harmony = new HarmonyLib.Harmony(FakeSellableId);
            try
            {
                ITrader trader = null;
                if (kind == "caravan")
                {
                    trader = Find.WorldObjects.Settlements.FirstOrDefault(s => s.Faction != null && !s.Faction.IsPlayer && s.TraderKind != null);
                    ctx.Require(trader != null, "no world settlement with a trader kind, so no caravan trader can be made for the control");
                }
                else
                {
                    TraderKindDef tk = DefDatabase<TraderKindDef>.AllDefsListForReading.FirstOrDefault(k => k.orbital);
                    ctx.Require(tk != null, "no orbital trader kind exists");
                    trader = new TradeShip(tk);
                }

                try
                {
                    ctx.Require(!TradeUtility.EverPlayerSellable(control.def),
                        $"control {control.def.defName} is sellable before the fake patch; it is not a usable control");

                    harmony.Patch(
                        typeof(TradeUtility).GetMethod(nameof(TradeUtility.PlayerSellableNow), new[] { typeof(Thing), typeof(ITrader) }),
                        postfix: new HarmonyMethod(typeof(TradeSteps).GetMethod(nameof(FakeSellablePostfix),
                            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)));

                    ctx.Require(TradeUtility.PlayerSellableNow(control, trader),
                        $"the fake PlayerSellableNow postfix is not live: control {control.def.defName} is still unsellable");

                    check();
                }
                finally
                {
                    if (trader is TradeShip ship)
                    {
                        ship.GetDirectlyHeldThings().ClearAndDestroyContents();
                    }
                }
            }
            finally
            {
                harmony.UnpatchAll(FakeSellableId);
                control.Destroy();
            }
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

        [Then("no orbital trade ship's generated stock contains a rescue statue", TimeoutSeconds = 300)]
        public Task ShipStockNeverHasStatue(PickleContext ctx)
        {
            return OnMain(() =>
            {
                RequireMap(ctx);
                ThingDef statueDef = DefDatabase<ThingDef>.GetNamedSilentFail("RescueStatue");
                ctx.Require(statueDef != null, "there is no ThingDef \"RescueStatue\"");

                int ships = 0, skipped = 0;
                var failures = new List<string>();
                foreach (TraderKindDef kind in DefDatabase<TraderKindDef>.AllDefsListForReading.Where(k => k.orbital))
                {
                    for (int i = 0; i < 5; i++)
                    {
                        TradeShip ship = null;
                        try
                        {
                            // The TradeShip constructor generates its stock (TradeShip.GenerateThings).
                            ship = new TradeShip(kind);
                            ships++;
                            foreach (Thing t in ship.GetDirectlyHeldThings())
                            {
                                if (t != null && t.GetInnerIfMinified().def == statueDef)
                                {
                                    failures.Add($"{kind.defName}'s trade ship stocks a rescue statue");
                                }
                            }
                        }
                        catch (Exception)
                        {
                            skipped++;
                            break;
                        }
                        finally
                        {
                            ship?.GetDirectlyHeldThings().ClearAndDestroyContents();
                        }
                    }
                }

                ctx.Attach("ship-stock-runs", $"{ships} trade ship(s) generated; {skipped} trader kind(s) skipped because they threw");
                ctx.Require(ships > 0, "no trade ship could be generated, so this check would pass for nothing");
                ctx.Assert(failures.Count == 0, "expected no trade ship stock to include a rescue statue; " + string.Join("; ", failures.Distinct()));
            });
        }
    }
}
