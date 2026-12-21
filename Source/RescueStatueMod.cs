using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RescueStatue
{
    /// <summary>
    /// Mod entry point. Creates the mod's Harmony instance and applies any patches in this
    /// assembly (version 1 has none: every behaviour uses a vanilla extension point).
    /// It also fixes the statue's bill: the implied RecipeDef counts ingredients by volume, which
    /// turns 500 silver (a smallVolume stuff) into 5000. At startup, after implied defs exist, every
    /// recipe that makes the statue is switched to IngredientValueGetter_PerItem (this mod's own getter; vanilla has no flat one).
    /// This is a def edit, not a Harmony patch; the costList is left alone.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class RescueStatueMod
    {
        public const string HarmonyId = "daraynlb.rescuestatue";

        static RescueStatueMod()
        {
            new Harmony(HarmonyId).PatchAll(typeof(RescueStatueMod).Assembly);
            FixBillIngredientCounting();
        }

        private static void FixBillIngredientCounting()
        {
            var classField = AccessTools.Field(typeof(RecipeDef), "ingredientValueGetterClass");
            var cacheField = AccessTools.Field(typeof(RecipeDef), "ingredientValueGetterInt");
            if (classField == null || cacheField == null)
            {
                Log.Warning("[Rescue Statue] Could not find RecipeDef.ingredientValueGetterClass/ingredientValueGetterInt; "
                    + "the statue bill may ask for 10 times the silver.");
                return;
            }

            ThingDef statue = DefDatabase<ThingDef>.GetNamedSilentFail("RescueStatue");
            if (statue == null)
            {
                return;
            }

            foreach (RecipeDef recipe in DefDatabase<RecipeDef>.AllDefsListForReading.ToList())
            {
                bool makesStatue = recipe.ProducedThingDef == statue
                    || (recipe.products != null && recipe.products.Any(p => p.thingDef == statue));
                if (!makesStatue)
                {
                    continue;
                }
                classField.SetValue(recipe, typeof(IngredientValueGetter_PerItem));
                cacheField.SetValue(recipe, null);
            }
        }
    }
}
