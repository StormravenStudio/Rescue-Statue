using RimWorld;
using Verse;

namespace RescueStatue
{
    /// <summary>
    /// References to this mod's own defs. No vanilla or DLC defs here.
    /// The hauling WorkGiverDef is looked up by its class, not through this list.
    /// </summary>
    [DefOf]
    public static class RescueStatueDefOf
    {
        public static ThingDef RescueStatue;

        public static JobDef RescueStatue_DoUpgradeWork;

        static RescueStatueDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RescueStatueDefOf));
        }
    }
}
