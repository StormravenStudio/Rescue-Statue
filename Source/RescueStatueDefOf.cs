using RimWorld;
using Verse;

namespace RescueStatue
{
    /// <summary>
    /// References to this mod's own defs. No vanilla or DLC defs here.
    /// The hauling WorkGiverDef is added together with the def itself (task T046).
    /// </summary>
    [DefOf]
    public static class RescueStatueDefOf
    {
        public static ThingDef RescueStatue;

        static RescueStatueDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RescueStatueDefOf));
        }
    }
}
