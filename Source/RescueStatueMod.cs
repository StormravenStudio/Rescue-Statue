using HarmonyLib;
using Verse;

namespace RescueStatue
{
    /// <summary>
    /// Mod entry point. Creates the mod's Harmony instance and applies any patches in this
    /// assembly. Version 1 has no patches: every behaviour uses a vanilla extension point.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class RescueStatueMod
    {
        public const string HarmonyId = "daraynlb.rescuestatue";

        static RescueStatueMod()
        {
            new Harmony(HarmonyId).PatchAll(typeof(RescueStatueMod).Assembly);
        }
    }
}
