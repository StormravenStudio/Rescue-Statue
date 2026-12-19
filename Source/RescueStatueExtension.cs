using System.Collections.Generic;
using Verse;

namespace RescueStatue
{
    /// <summary>
    /// Every tunable number for the statue, read from its ThingDef. C# never hard-codes these.
    /// </summary>
    public class RescueStatueExtension : DefModExtension
    {
        /// <summary>How often the auto check runs. Informational: the check runs on TickRare.</summary>
        public int checkIntervalTicks = 250;

        /// <summary>
        /// The default auto threshold (0..1): a new statue rescues a pawn whose overall health is at or
        /// below this. Each statue keeps its own value, between the two limits below.
        /// </summary>
        public float healthThreshold = 0.25f;

        /// <summary>Lowest auto threshold the player can set (0..1).</summary>
        public float autoThresholdMin = 0.05f;

        /// <summary>Highest auto threshold the player can set (0..1).</summary>
        public float autoThresholdMax = 0.50f;

        /// <summary>Auto mode also rescues a pawn who will bleed out in less than this many hours.</summary>
        public float bleedOutHoursThreshold = 2f;

        /// <summary>Auto mode skips pawns within this many cells of the statue's footprint.</summary>
        public float autoSkipRadius = 2f;

        /// <summary>Stage 0 is the statue as built; each later stage is one upgrade.</summary>
        public List<RescueStatueStage> stages = new List<RescueStatueStage>();

        public int LastStageIndex => stages.Count - 1;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
            {
                yield return error;
            }

            if (stages == null || stages.Count == 0)
            {
                yield return "RescueStatueExtension needs at least one stage.";
                yield break;
            }

            if (!(autoThresholdMin > 0f && autoThresholdMin <= healthThreshold && healthThreshold <= autoThresholdMax && autoThresholdMax <= 1f))
            {
                yield return "RescueStatueExtension needs 0 < autoThresholdMin <= healthThreshold <= autoThresholdMax <= 1.";
            }

            if (bleedOutHoursThreshold < 0f)
            {
                yield return "RescueStatueExtension.bleedOutHoursThreshold must not be negative.";
            }

            if (autoSkipRadius < 0f)
            {
                yield return "RescueStatueExtension.autoSkipRadius must not be negative.";
            }

            for (int i = 0; i < stages.Count; i++)
            {
                RescueStatueStage stage = stages[i];
                if (stage == null)
                {
                    yield return $"RescueStatueExtension stage {i} is empty.";
                    continue;
                }

                if (stage.maxCharges < 1)
                {
                    yield return $"RescueStatueExtension stage {i}: maxCharges must be at least 1.";
                }

                if (stage.cooldownDays <= 0f)
                {
                    yield return $"RescueStatueExtension stage {i}: cooldownDays must be more than 0.";
                }

                if (stage.labelKey.NullOrEmpty())
                {
                    yield return $"RescueStatueExtension stage {i}: labelKey is missing.";
                }

                if (stage.texPath.NullOrEmpty())
                {
                    yield return $"RescueStatueExtension stage {i}: texPath is missing.";
                }

                if (i > 0)
                {
                    if (stage.upgradeWork <= 0f)
                    {
                        yield return $"RescueStatueExtension stage {i}: upgradeWork must be more than 0.";
                    }

                    if (stage.upgradeCost == null || stage.upgradeCost.Count == 0)
                    {
                        yield return $"RescueStatueExtension stage {i}: upgradeCost must not be empty.";
                    }
                    else
                    {
                        foreach (ThingDefCountClass cost in stage.upgradeCost)
                        {
                            if (cost?.thingDef == null || cost.count <= 0)
                            {
                                yield return $"RescueStatueExtension stage {i}: every upgradeCost line needs a material and a count above 0.";
                            }
                        }
                    }
                }
            }
        }
    }

    /// <summary>One row of the stage table: charges, cooldown, the cost to reach it, and its look.</summary>
    public class RescueStatueStage
    {
        /// <summary>Keyed string with the stage's name (Built / Silver / Gold / Jade).</summary>
        public string labelKey;

        public int maxCharges = 1;

        public float cooldownDays = 1f;

        /// <summary>Materials needed to upgrade to this stage. Empty for stage 0.</summary>
        public List<ThingDefCountClass> upgradeCost = new List<ThingDefCountClass>();

        /// <summary>
        /// Raw work to install this upgrade, like vanilla WorkToBuild (the game shows it divided by 60).
        /// 0 for stage 0.
        /// </summary>
        public float upgradeWork;

        /// <summary>Texture for this stage's look.</summary>
        public string texPath;
    }
}
