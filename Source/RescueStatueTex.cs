using UnityEngine;
using Verse;

namespace RescueStatue
{
    /// <summary>Gizmo icons, loaded once at startup on the main thread.</summary>
    [StaticConstructorOnStartup]
    public static class RescueStatueTex
    {
        public static readonly Texture2D ModeAuto = ContentFinder<Texture2D>.Get("UI/Commands/RescueStatue/ModeAuto");

        public static readonly Texture2D ModeManual = ContentFinder<Texture2D>.Get("UI/Commands/RescueStatue/ModeManual");

        public static readonly Texture2D Rescue = ContentFinder<Texture2D>.Get("UI/Commands/RescueStatue/Rescue");

        public static readonly Texture2D ToggleSlaves = ContentFinder<Texture2D>.Get("UI/Commands/RescueStatue/ToggleSlaves");

        public static readonly Texture2D ToggleAnimals = ContentFinder<Texture2D>.Get("UI/Commands/RescueStatue/ToggleAnimals");

        public static readonly Texture2D AutoThreshold = ContentFinder<Texture2D>.Get("UI/Commands/RescueStatue/AutoThreshold");

        public static readonly Texture2D Upgrade = ContentFinder<Texture2D>.Get("UI/Commands/RescueStatue/Upgrade");

        public static readonly Texture2D CancelUpgrade = ContentFinder<Texture2D>.Get("UI/Commands/RescueStatue/CancelUpgrade");

        /// <summary>The charge wisp's material (glowing, see-through edges).</summary>
        public static readonly Material Wisp = MaterialPool.MatFrom("Things/Building/RescueStatue/RescueStatue_Wisp", ShaderDatabase.MoteGlow);
    }
}
