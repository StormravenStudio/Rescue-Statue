using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RescueStatue
{
    // FR-029: the statue can never be sold and no trader stocks it. The def sets tradeability
    // None, but other trade mods can switch tradeability or sellability at runtime (for example
    // by setting every def to All during a trade). These patches run after them and have the
    // last word.
    internal static class TradePatchHelper
    {
        // The other trade mod's packageId could not be confirmed, so the patches rely on
        // Priority.Last alone (no HarmonyAfter).
        internal static bool IsStatue(Thing thing)
        {
            ThingDef def = thing?.GetInnerIfMinified()?.def;
            return def != null && def == RescueStatueDefOf.RescueStatue;
        }
    }

    [HarmonyPatch(typeof(TradeUtility), nameof(TradeUtility.EverPlayerSellable))]
    internal static class Patch_EverPlayerSellable
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(ThingDef __0, ref bool __result)
        {
            if (__0 != null && __0 == RescueStatueDefOf.RescueStatue)
            {
                __result = false;
            }
        }
    }

    [HarmonyPatch(typeof(TradeUtility), nameof(TradeUtility.PlayerSellableNow))]
    internal static class Patch_PlayerSellableNow
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(Thing __0, ref bool __result)
        {
            if (__result && TradePatchHelper.IsStatue(__0))
            {
                __result = false;
            }
        }
    }

    // Defensive safety net: with tradeability None no trader should stock the statue anyway. This
    // only removes it if another mod's stock generation adds one to a trade ship.
    [HarmonyPatch(typeof(TradeShip), nameof(TradeShip.GenerateThings))]
    internal static class Patch_TradeShipGenerateThings
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(TradeShip __instance)
        {
            ThingOwner stock = __instance.GetDirectlyHeldThings();
            if (stock == null)
            {
                return;
            }

            for (int i = stock.Count - 1; i >= 0; i--)
            {
                Thing thing = stock[i];
                if (TradePatchHelper.IsStatue(thing))
                {
                    stock.Remove(thing);
                    thing.Destroy();
                }
            }
        }
    }
}
