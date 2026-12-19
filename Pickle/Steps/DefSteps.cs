using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static RescueStatue.Steps.CommonSteps;

namespace RescueStatue.Steps
{
    /// <summary>
    /// The steps of rescue-statue-defs.feature (T056): the statue's building rules and stage table,
    /// read from the loaded defs only. No save is needed; they run at the main menu.
    ///
    /// What each step checks is in specs/001-rescue-statue/qa-report.md, "Defs (no save)". Shared rules:
    /// "the statue" is ThingDef RescueStatue; "the bill" is the one RecipeDef whose ProducedThingDef is
    /// the statue (none, or more than one, is a test failure); "the stage table" is the statue's
    /// RescueStatueExtension.stages (a missing extension is a test failure). A def name given in quotes
    /// that doesn't exist is a setup error (ctx.Require), so a typo never makes a "can't" step pass.
    ///
    /// Threading: every step does all of its def access inside OnMain.
    /// </summary>
    [PickleSteps]
    public class DefSteps
    {
        private const string StatueDefName = "RescueStatue";
        private const string SculptingTableDefName = "TableSculpting";
        private const float CooldownTolerance = 0.001f;

        /// <summary>Stage names in table order (index = position), with the labelKey each stage must have.</summary>
        private static readonly string[] StageNames = { "built", "silver", "gold", "jade" };
        private static readonly string[] StageLabelKeys = { "RescueStatue_Stage_Built", "RescueStatue_Stage_Silver", "RescueStatue_Stage_Gold", "RescueStatue_Stage_Jade" };

        // ====================================================================================
        // The bill
        // ====================================================================================

        [Then("the sculptor's table offers a bill for the rescue statue")]
        public Task TableOffersBill(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ThingDef statue = RequireStatueDef(ctx);
                RecipeDef bill = TheBill(ctx, statue);
                ThingDef table = RequireThingDef(ctx, SculptingTableDefName);
                List<ThingDef> users = bill.AllRecipeUsers?.ToList() ?? new List<ThingDef>();
                ctx.Assert(users.Contains(table),
                    $"expected the bill {bill.defName} to be offered at {table.defName}; it is offered at: {DescribeDefs(users)}");
            });
        }

        [Then("the rescue statue bill needs no research")]
        public Task BillNeedsNoResearch(PickleContext ctx)
        {
            return OnMain(() =>
            {
                RecipeDef bill = TheBill(ctx, RequireStatueDef(ctx));
                ctx.Assert(bill.researchPrerequisite == null,
                    $"expected the bill {bill.defName} to need no research; its researchPrerequisite is {bill.researchPrerequisite?.defName}");
                ctx.Assert(bill.researchPrerequisites == null || bill.researchPrerequisites.Count == 0,
                    $"expected the bill {bill.defName} to need no research; its researchPrerequisites are {DescribeDefs(bill.researchPrerequisites)}");
            });
        }

        [Then("the rescue statue bill needs Artistic {int}")]
        public Task BillNeedsArtistic(PickleContext ctx, int level)
        {
            return OnMain(() =>
            {
                RecipeDef bill = TheBill(ctx, RequireStatueDef(ctx));
                List<SkillRequirement> reqs = bill.skillRequirements ?? new List<SkillRequirement>();
                string actual = reqs.Count == 0
                    ? "none"
                    : string.Join(", ", reqs.Select(r => $"{r.skill?.defName ?? "(null)"} {r.minLevel}"));
                bool ok = reqs.Count == 1 && reqs[0].skill == SkillDefOf.Artistic && reqs[0].minLevel == level;
                ctx.Assert(ok, $"expected the bill {bill.defName} to need exactly Artistic {level} and no other skill; it needs: {actual}");
            });
        }

        // ====================================================================================
        // Cost and material
        // ====================================================================================

        [Then("the rescue statue costs {int} stone blocks of any kind, {int} silver and {int} jade")]
        public Task StatueCosts(PickleContext ctx, int stone, int silver, int jade)
        {
            return OnMain(() =>
            {
                ThingDef statue = RequireStatueDef(ctx);
                ThingDef silverDef = RequireThingDef(ctx, "Silver");
                ThingDef jadeDef = RequireThingDef(ctx, "Jade");

                ctx.Assert(statue.MadeFromStuff, $"expected {statue.defName} to be made from a material (stuff); it is not");

                List<StuffCategoryDef> cats = statue.stuffCategories ?? new List<StuffCategoryDef>();
                ctx.Assert(cats.Count == 1 && cats[0] == StuffCategoryDefOf.Stony,
                    $"expected {statue.defName}'s stuff categories to be exactly [Stony] (any kind of stone block); they are {DescribeDefs(cats)}");

                ctx.Assert(statue.costStuffCount == stone,
                    $"expected {statue.defName} to cost {stone} stone blocks; its costStuffCount is {statue.costStuffCount}");

                List<ThingDefCountClass> cost = statue.costList ?? new List<ThingDefCountClass>();
                bool ok = cost.Count == 2
                    && cost.Count(c => c?.thingDef == silverDef && c.count == silver) == 1
                    && cost.Count(c => c?.thingDef == jadeDef && c.count == jade) == 1;
                ctx.Assert(ok, $"expected {statue.defName}'s fixed cost to be exactly {silver} Silver and {jade} Jade; it is {DescribeCost(cost)}");
            });
        }

        [Then("the rescue statue can be made from {string}")]
        public Task CanBeMadeFrom(PickleContext ctx, string stuffName) => CheckMadeFrom(ctx, stuffName, expectAllowed: true);

        [Then("the rescue statue can't be made from {string}")]
        public Task CantBeMadeFrom(PickleContext ctx, string stuffName) => CheckMadeFrom(ctx, stuffName, expectAllowed: false);

        /// <summary>Both sides must agree: the def's allowed stuff (GenStuff.AllowedStuffsFor) and the
        /// filter of the bill's one stuff ingredient (the ingredient that is not fixed).</summary>
        private static Task CheckMadeFrom(PickleContext ctx, string stuffName, bool expectAllowed)
        {
            return OnMain(() =>
            {
                ThingDef stuff = RequireThingDef(ctx, stuffName);
                ThingDef statue = RequireStatueDef(ctx);
                RecipeDef bill = TheBill(ctx, statue);

                List<IngredientCount> stuffIngredients = (bill.ingredients ?? new List<IngredientCount>()).Where(i => !i.IsFixedIngredient).ToList();
                ctx.Assert(stuffIngredients.Count == 1,
                    $"expected the bill {bill.defName} to have exactly one stuff ingredient (not fixed); it has {stuffIngredients.Count}: {string.Join(" | ", stuffIngredients.Select(i => i.ToString()))}");

                bool defSide = GenStuff.AllowedStuffsFor(statue).Contains(stuff);
                bool billSide = stuffIngredients[0].filter != null && stuffIngredients[0].filter.Allows(stuff);

                ctx.Assert(defSide == billSide,
                    $"the def and the bill disagree about {stuff.defName}: {statue.defName}'s allowed stuff {(defSide ? "accepts" : "refuses")} it, "
                    + $"the bill {bill.defName}'s stuff ingredient {(billSide ? "accepts" : "refuses")} it");

                ctx.Assert(defSide == expectAllowed,
                    $"expected the rescue statue {(expectAllowed ? "to be" : "not to be")} makeable from {stuff.defName}; "
                    + $"both the def's allowed stuff and the bill's stuff ingredient {(defSide ? "accept" : "refuse")} it");
            });
        }

        // ====================================================================================
        // Size and stage table
        // ====================================================================================

        [Then("the rescue statue is {int} by {int}")]
        public Task StatueSize(PickleContext ctx, int x, int z)
        {
            return OnMain(() =>
            {
                ThingDef statue = RequireStatueDef(ctx);
                ctx.Assert(statue.size.x == x && statue.size.z == z,
                    $"expected {statue.defName} to be {x} by {z}; it is {statue.size.x} by {statue.size.z}");
            });
        }

        [Then("the rescue statue has {int} stages")]
        public Task StageCount(PickleContext ctx, int count)
        {
            return OnMain(() =>
            {
                List<RescueStatueStage> stages = StageTable(ctx, RequireStatueDef(ctx));
                ctx.Assert(stages.Count == count, $"expected the stage table to have {count} stages; it has {stages.Count}");
            });
        }

        [Then("stage {string} of the rescue statue has {int} charges and a {string} day cooldown")]
        public Task StageChargesAndCooldown(PickleContext ctx, string stageName, int charges, string cooldownText)
        {
            return OnMain(() =>
            {
                ctx.Require(float.TryParse(cooldownText, NumberStyles.Float, CultureInfo.InvariantCulture, out float cooldown),
                    $"\"{cooldownText}\" is not a number of days (invariant culture, for example \"2.5\")");

                RescueStatueStage stage = RequireStage(ctx, stageName, allowBuilt: true, out int index);
                ctx.Assert(stage.maxCharges == charges,
                    $"expected stage \"{stageName}\" (index {index}) to have {charges} charges; it has {stage.maxCharges}");
                ctx.Assert(Math.Abs(stage.cooldownDays - cooldown) <= CooldownTolerance,
                    $"expected stage \"{stageName}\" (index {index}) to have a {cooldown.ToString(CultureInfo.InvariantCulture)} day cooldown; "
                    + $"it has {stage.cooldownDays.ToString(CultureInfo.InvariantCulture)}");
            });
        }

        [Then("stage {string} of the rescue statue costs {int} {string} to reach")]
        public Task StageUpgradeCost(PickleContext ctx, string stageName, int count, string materialName)
        {
            return OnMain(() =>
            {
                ThingDef material = RequireThingDef(ctx, materialName);
                RescueStatueStage stage = RequireStage(ctx, stageName, allowBuilt: false, out int index);
                List<ThingDefCountClass> cost = stage.upgradeCost ?? new List<ThingDefCountClass>();
                bool ok = cost.Count == 1 && cost[0]?.thingDef?.defName == material.defName && cost[0].count == count;
                ctx.Assert(ok, $"expected stage \"{stageName}\" (index {index}) to cost exactly {count} {material.defName} to reach; it costs {DescribeCost(cost)}");
            });
        }

        // ====================================================================================
        // Trading (C4, FR-029)
        // ====================================================================================

        [Then("the rescue statue can't be traded by the player or by any trader")]
        public Task CantBeTraded(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ThingDef statue = RequireStatueDef(ctx);
                ctx.Assert(statue.tradeability == Tradeability.None, $"expected {statue.defName}'s tradeability to be None; it is {statue.tradeability}");
                ctx.Assert(!statue.tradeability.PlayerCanSell(), $"expected the player not to be able to sell {statue.defName}, but tradeability {statue.tradeability} allows it");
                ctx.Assert(!statue.tradeability.TraderCanSell(), $"expected no trader to be able to sell {statue.defName}, but tradeability {statue.tradeability} allows it");
                ctx.Assert(!TradeUtility.EverPlayerSellable(statue), $"expected TradeUtility.EverPlayerSellable({statue.defName}) to be false; it is true");
            });
        }

        [Then("the rescue statue still has a market value above 0 silver")]
        public Task StillHasMarketValue(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ThingDef statue = RequireStatueDef(ctx);
                float value = statue.GetStatValueAbstract(StatDefOf.MarketValue, GenStuff.DefaultStuffFor(statue));
                ctx.Assert(value > 0f, $"expected {statue.defName}'s market value to stay above 0 silver; it is {value}");
            });
        }

        [Then("no trader kind in the game will trade the rescue statue")]
        public Task NoTraderKindTrades(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ThingDef statue = RequireStatueDef(ctx);
                ThingDef steel = RequireThingDef(ctx, "Steel");
                List<TraderKindDef> kinds = DefDatabase<TraderKindDef>.AllDefsListForReading;
                ctx.Require(kinds.Count > 0, "there are no trader kinds in the game, so this check would pass for nothing");
                AttachTomesDiagnostic(ctx, statue);

                var failures = new List<string>();
                bool steelHandled = false;
                int generatorsChecked = 0;
                foreach (TraderKindDef kind in kinds)
                {
                    if (kind == null)
                    {
                        failures.Add("a null entry in the trader kind list");
                        continue;
                    }

                    try
                    {
                        if (kind.WillTrade(statue))
                        {
                            failures.Add($"{kind.defName} will trade it");
                        }
                    }
                    catch (Exception ex)
                    {
                        failures.Add($"{kind.defName}: WillTrade(rescue statue) threw {DescribeException(ex)}");
                    }

                    if (kind.stockGenerators == null)
                    {
                        failures.Add($"{kind.defName} has a null stockGenerators list");
                        continue;
                    }

                    for (int i = 0; i < kind.stockGenerators.Count; i++)
                    {
                        StockGenerator gen = kind.stockGenerators[i];
                        if (gen == null)
                        {
                            failures.Add($"{kind.defName} has a null stock generator at index {i}");
                            continue;
                        }

                        string who = $"{kind.defName}'s generator #{i} ({gen.GetType().FullName})";
                        try
                        {
                            generatorsChecked++;
                            if (gen.HandlesThingDef(statue))
                            {
                                failures.Add($"{who} handles the rescue statue");
                            }
                        }
                        catch (Exception ex)
                        {
                            failures.Add($"{who}: HandlesThingDef(rescue statue) threw {DescribeException(ex)}");
                        }

                        try
                        {
                            steelHandled |= gen.HandlesThingDef(steel);
                        }
                        catch (Exception)
                        {
                            // Already reported above if it also throws for the statue; Steel is only the guard.
                        }
                    }
                }

                ctx.Attach("trader-kinds-checked", $"{kinds.Count} trader kind(s), {generatorsChecked} stock generator(s) checked");
                ctx.Assert(failures.Count == 0, "expected no trader kind to trade or stock the rescue statue; found: " + string.Join("; ", failures));
                ctx.Require(steelHandled, "no trader kind has a stock generator that handles Steel, so the generator check can't be trusted");
            });
        }

        // ====================================================================================
        // Helpers (main thread)
        // ====================================================================================

        private static ThingDef RequireThingDef(PickleContext ctx, string defName)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            ctx.Require(def != null, $"there is no ThingDef \"{defName}\" (typo, or a mod missing from the test mod list?)");
            return def;
        }

        private static ThingDef RequireStatueDef(PickleContext ctx) => RequireThingDef(ctx, StatueDefName);

        /// <summary>The one recipe that makes the statue; none, or more than one, is a test failure.</summary>
        private static RecipeDef TheBill(PickleContext ctx, ThingDef statue)
        {
            List<RecipeDef> bills = DefDatabase<RecipeDef>.AllDefsListForReading.Where(r => r.ProducedThingDef == statue).ToList();
            ctx.Assert(bills.Count == 1, $"expected exactly one recipe that makes {statue.defName}; found {bills.Count}: {DescribeDefs(bills)}");
            return bills[0];
        }

        private static List<RescueStatueStage> StageTable(PickleContext ctx, ThingDef statue)
        {
            RescueStatueExtension ext = statue.GetModExtension<RescueStatueExtension>();
            ctx.Assert(ext != null, $"{statue.defName} has no RescueStatueExtension, so there is no stage table");
            ctx.Assert(ext.stages != null, $"{statue.defName}'s RescueStatueExtension has no stage list");
            return ext.stages;
        }

        /// <summary>Maps a stage name to its index (built 0, silver 1, gold 2, jade 3) and checks the
        /// row there has the matching labelKey, so a reordered table is caught. An unknown name, an
        /// index past the table's end, or "built" when <paramref name="allowBuilt"/> is false, is a
        /// setup error.</summary>
        private static RescueStatueStage RequireStage(PickleContext ctx, string stageName, bool allowBuilt, out int index)
        {
            index = Array.FindIndex(StageNames, n => string.Equals(n, stageName, StringComparison.OrdinalIgnoreCase));
            ctx.Require(index >= 0, $"\"{stageName}\" is not a stage name; use one of: {string.Join(", ", StageNames)}");
            ctx.Require(allowBuilt || index > 0, $"stage \"{stageName}\" is the statue as built; it isn't reached by an upgrade, so it has no upgrade cost to check");

            List<RescueStatueStage> stages = StageTable(ctx, RequireStatueDef(ctx));
            ctx.Require(index < stages.Count, $"stage \"{stageName}\" is index {index}, but the stage table has only {stages.Count} stage(s)");

            RescueStatueStage stage = stages[index];
            ctx.Assert(stage != null, $"stage \"{stageName}\" (index {index}) is empty in the stage table");
            ctx.Assert(stage.labelKey == StageLabelKeys[index],
                $"expected stage index {index} to be \"{stageName}\" with labelKey {StageLabelKeys[index]}; its labelKey is {stage.labelKey ?? "(none)"} (stage table out of order?)");
            return stage;
        }

        /// <summary>Diagnostic only, never a pass condition: which defs make StockGenerator_Tomes.HandlesThingDef
        /// throw, and which list fields of the statue are null (compared with a vanilla sculpture).</summary>
        private static void AttachTomesDiagnostic(PickleContext ctx, ThingDef statue)
        {
            var sb = new System.Text.StringBuilder();
            var tomes = new StockGenerator_Tomes();
            foreach (string name in new[] { "RescueStatue", "SculptureLarge", "SculptureSmall", "Wall", "Table1x2c", "Silver", "Steel" })
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(name);
                if (def == null)
                {
                    sb.AppendLine($"{name}: no such def");
                    continue;
                }

                string result;
                try
                {
                    result = "returns " + tomes.HandlesThingDef(def);
                }
                catch (Exception ex)
                {
                    result = "THROWS " + DescribeException(ex);
                }

                sb.AppendLine($"StockGenerator_Tomes.HandlesThingDef({name}): {result}");
            }

            foreach (string name in new[] { "RescueStatue", "SculptureLarge", "Wall" })
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(name);
                if (def == null)
                {
                    continue;
                }

                string FieldState(string label, System.Collections.IEnumerable list) => list == null ? label + "=NULL" : label + "=" + list.Cast<object>().Count();
                sb.AppendLine($"{name} lists: tradeability={def.tradeability}, "
                    + FieldState("tradeTags", def.tradeTags) + ", "
                    + FieldState("thingSetMakerTags", def.thingSetMakerTags) + ", "
                    + FieldState("thingCategories", def.thingCategories) + ", "
                    + FieldState("comps", def.comps) + ", "
                    + FieldState("weaponTags", def.weaponTags) + ", "
                    + FieldState("apparel.tags", def.apparel?.tags) + ", "
                    + FieldState("stuffCategories", def.stuffCategories) + ", "
                    + FieldState("costList", def.costList) + ", "
                    + FieldState("placeWorkers", def.placeWorkers) + ", "
                    + FieldState("modExtensions", def.modExtensions) + ", "
                    + $"recipeMaker={(def.recipeMaker == null ? "NULL" : "set")}, building={(def.building == null ? "NULL" : "set")}, "
                    + $"category={def.category}, techLevel={def.techLevel}");
            }

            ctx.Attach("tomes-diagnostic", sb.ToString());
        }

        private static string DescribeException(Exception ex)
        {
            string[] lines = (ex.StackTrace ?? "(no stack trace)").Split('\n');
            string top = string.Join(" | ", lines.Take(4).Select(l => l.Trim()));
            return $"{ex.GetType().Name}: {ex.Message} at {top}";
        }

        private static string DescribeDefs<T>(IEnumerable<T> defs) where T : Def
        {
            List<T> list = defs?.ToList() ?? new List<T>();
            return list.Count == 0 ? "none" : "[" + string.Join(", ", list.Select(d => d?.defName ?? "(null)")) + "]";
        }

        private static string DescribeCost(List<ThingDefCountClass> cost)
        {
            return cost == null || cost.Count == 0
                ? "nothing"
                : string.Join(", ", cost.Select(c => c == null ? "(null line)" : $"{c.count} {c.thingDef?.defName ?? "(null)"}"));
        }
    }
}
