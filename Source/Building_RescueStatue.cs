using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RescueStatue
{
    /// <summary>How the statue chooses who to rescue.</summary>
    public enum RescueMode
    {
        /// <summary>Rescues eligible pawns close to death on its own.</summary>
        Auto,

        /// <summary>Rescues only the pawn the player picks.</summary>
        Manual,
    }

    /// <summary>
    /// The Rescue Statue. Holds all of its state (stage, charges, recharge progress, mode,
    /// toggles, upgrade in progress and delivered materials) and saves it in ExposeData.
    /// All numbers come from the def's <see cref="RescueStatueExtension"/>.
    /// </summary>
    public class Building_RescueStatue : Building_Art, IThingHolder
    {
        private int stage;
        private int charges;
        private int rechargeTicks;
        private RescueMode mode = RescueMode.Auto;
        private bool rescueSlaves = true;
        private bool rescueAnimals = true;
        private int pendingStage = -1;
        private ThingOwner<Thing> innerContainer;
        private bool initialized;

        public Building_RescueStatue()
        {
            innerContainer = new ThingOwner<Thing>(this);
        }

        // ---------------------------------------------------------------------------------
        // Derived values (not saved)
        // ---------------------------------------------------------------------------------

        /// <summary>The stage table and thresholds from the def.</summary>
        public RescueStatueExtension Ext => def?.GetModExtension<RescueStatueExtension>();

        /// <summary>The stage table row for the current stage, or null if the def has none.</summary>
        public RescueStatueStage CurrentStageDef
        {
            get
            {
                RescueStatueExtension ext = Ext;
                if (ext?.stages == null || ext.stages.Count == 0)
                {
                    return null;
                }

                return ext.stages[ClampStage(stage, ext)];
            }
        }

        /// <summary>Index of the last stage in the table (0 if the table is missing).</summary>
        public int LastStage
        {
            get
            {
                RescueStatueExtension ext = Ext;
                return ext?.stages == null || ext.stages.Count == 0 ? 0 : ext.LastStageIndex;
            }
        }

        // ---------------------------------------------------------------------------------
        // Public read-only state (contracts/test-hooks.md)
        // ---------------------------------------------------------------------------------

        public int Stage => stage;

        public int Charges => charges;

        public int MaxCharges => CurrentStageDef?.maxCharges ?? 1;

        public int CooldownTicks => CurrentStageDef == null ? GenDate.TicksPerDay : (int)(CurrentStageDef.cooldownDays * GenDate.TicksPerDay);

        public int RechargeTicks => rechargeTicks;

        public int TicksToNextCharge => CooldownTicks - rechargeTicks;

        public RescueMode Mode
        {
            get => mode;
            set => mode = value;
        }

        public bool RescueSlaves
        {
            get => rescueSlaves;
            set => rescueSlaves = value;
        }

        public bool RescueAnimals
        {
            get => rescueAnimals;
            set => rescueAnimals = value;
        }

        public int PendingStage => pendingStage;

        // ---------------------------------------------------------------------------------
        // Rescues (FR-007, FR-017)
        // ---------------------------------------------------------------------------------

        /// <summary>Reused by the auto check so it allocates nothing per tick.</summary>
        private static readonly List<Pawn> tmpAutoTargets = new List<Pawn>();

        /// <summary>
        /// What TickRare does for auto mode, callable directly by tests: rescues every eligible pawn
        /// close to death, lowest health first, one charge each, while charges remain. Does nothing
        /// (and looks at no pawns) unless the statue is spawned, in auto mode and has a charge.
        /// </summary>
        public void DoAutoCheck()
        {
            if (!Spawned || mode != RescueMode.Auto || charges <= 0)
            {
                return;
            }

            tmpAutoTargets.Clear();
            RescueUtility.CollectAutoTargets(this, tmpAutoTargets);
            for (int i = 0; i < tmpAutoTargets.Count && charges > 0; i++)
            {
                TrySpendChargeFor(tmpAutoTargets[i]);
            }

            tmpAutoTargets.Clear();
        }

        /// <summary>
        /// Rescues the pawn and spends one charge, but only if the pawn was actually moved (FR-017).
        /// If the statue was full, the recharge starts from zero.
        /// </summary>
        private bool TrySpendChargeFor(Pawn p)
        {
            if (charges <= 0)
            {
                return false;
            }

            bool wasFull = charges >= MaxCharges;
            if (!RescueUtility.DoRescue(this, p))
            {
                return false;
            }

            charges--;
            if (wasFull)
            {
                rechargeTicks = 0;
            }

            return true;
        }

        /// <summary>
        /// What the Rescue button does once a pawn is picked: only in manual mode, with a charge
        /// left and an eligible pawn (any health). Returns whether the pawn was moved.
        /// </summary>
        public bool TryRescueManual(Pawn p)
        {
            if (!Spawned || mode != RescueMode.Manual || charges <= 0 || !RescueUtility.IsEligible(p, this, manual: true))
            {
                return false;
            }

            return TrySpendChargeFor(p);
        }

        // ---------------------------------------------------------------------------------
        // Gizmos and inspect text (contracts/gizmos-and-text.md)
        // ---------------------------------------------------------------------------------

        private static string ModeLabel(RescueMode m) => (m == RescueMode.Auto ? "RescueStatue_Mode_Auto" : "RescueStatue_Mode_Manual").Translate();

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos())
            {
                yield return g;
            }

            if (!Spawned || Faction != Faction.OfPlayer)
            {
                yield break;
            }

            yield return new Command_Action
            {
                defaultLabel = "RescueStatue_Command_Mode".Translate(ModeLabel(mode)),
                defaultDesc = "RescueStatue_Command_ModeDesc".Translate(),
                icon = mode == RescueMode.Auto ? RescueStatueTex.ModeAuto : RescueStatueTex.ModeManual,
                action = () => mode = mode == RescueMode.Auto ? RescueMode.Manual : RescueMode.Auto,
            };

            if (mode == RescueMode.Manual)
            {
                var rescue = new Command_Target
                {
                    defaultLabel = "RescueStatue_Command_Rescue".Translate(),
                    defaultDesc = "RescueStatue_Command_RescueDesc".Translate(),
                    icon = RescueStatueTex.Rescue,
                    targetingParams = new TargetingParameters
                    {
                        canTargetPawns = true,
                        canTargetBuildings = false,
                        canTargetItems = false,
                        mapObjectTargetsMustBeAutoAttackable = false,
                        validator = t => t.Thing is Pawn p && RescueUtility.IsEligible(p, this, manual: true),
                    },
                    action = t =>
                    {
                        if (t.Thing is Pawn p)
                        {
                            TryRescueManual(p);
                        }
                    },
                };
                if (charges <= 0)
                {
                    rescue.Disable("RescueStatue_NoCharges".Translate(TicksToNextCharge.ToStringTicksToPeriod()));
                }

                yield return rescue;
            }

            if (ModsConfig.IdeologyActive)
            {
                yield return new Command_Toggle
                {
                    defaultLabel = "RescueStatue_Command_ToggleSlaves".Translate(),
                    defaultDesc = "RescueStatue_Command_ToggleSlavesDesc".Translate(),
                    icon = RescueStatueTex.ToggleSlaves,
                    isActive = () => rescueSlaves,
                    toggleAction = () => rescueSlaves = !rescueSlaves,
                };
            }

            yield return new Command_Toggle
            {
                defaultLabel = "RescueStatue_Command_ToggleAnimals".Translate(),
                defaultDesc = "RescueStatue_Command_ToggleAnimalsDesc".Translate(),
                icon = RescueStatueTex.ToggleAnimals,
                isActive = () => rescueAnimals,
                toggleAction = () => rescueAnimals = !rescueAnimals,
            };

            if (Prefs.DevMode)
            {
                yield return new Command_Action
                {
                    defaultLabel = "Dev: refill / empty charges",
                    defaultDesc = "Dev mode only. Sets the charges to the maximum, or to 0 when already full.",
                    action = () => DebugSetCharges(charges >= MaxCharges ? 0 : MaxCharges),
                };
            }
        }

        /// <summary>Base text, then stage, charges, next charge or recharge time, and mode.</summary>
        public override string GetInspectString()
        {
            // Lines are joined with "\n" (what RimWorld splits on); the text never ends in a blank line.
            var lines = new List<string>();
            string baseText = base.GetInspectString();
            if (!baseText.NullOrEmpty())
            {
                lines.Add(baseText.TrimEnd('\r', '\n'));
            }

            RescueStatueStage st = CurrentStageDef;
            if (st != null)
            {
                lines.Add("RescueStatue_Inspect_Stage".Translate(st.labelKey.Translate()).ToString());
            }

            lines.Add("RescueStatue_Inspect_Charges".Translate(charges, MaxCharges).ToString());
            lines.Add(charges < MaxCharges
                ? "RescueStatue_Inspect_NextCharge".Translate(TicksToNextCharge.ToStringTicksToPeriod()).ToString()
                : "RescueStatue_Inspect_Cooldown".Translate(CooldownTicks.ToStringTicksToPeriod()).ToString());
            lines.Add("RescueStatue_Inspect_Mode".Translate(ModeLabel(mode)).ToString());
            return string.Join("\n", lines);
        }

        // ---------------------------------------------------------------------------------
        // Ticking (research R3)
        // ---------------------------------------------------------------------------------

        public override void TickRare()
        {
            base.TickRare();
            TickRecharge();
            DoAutoCheck();
        }

        /// <summary>
        /// One rare tick of recharge: below the maximum, progress grows by one rare-tick interval and
        /// turns into a charge once it reaches the cooldown (at most one per tick). At the maximum
        /// nothing builds up (FR-019).
        /// </summary>
        private void TickRecharge()
        {
            if (charges >= MaxCharges)
            {
                rechargeTicks = 0;
                return;
            }

            rechargeTicks += GenTicks.TickRareInterval;
            if (rechargeTicks >= CooldownTicks)
            {
                rechargeTicks -= CooldownTicks;
                charges++;
            }

            if (charges >= MaxCharges)
            {
                rechargeTicks = 0;
            }
        }

        /// <summary>Sets the charges (clamped to 0..MaxCharges). Used by tests and a dev-mode gizmo.</summary>
        public void DebugSetCharges(int n)
        {
            charges = n < 0 ? 0 : (n > MaxCharges ? MaxCharges : n);
            if (charges >= MaxCharges)
            {
                rechargeTicks = 0;
            }
        }

        // ---------------------------------------------------------------------------------
        // IThingHolder: delivered upgrade materials
        // ---------------------------------------------------------------------------------

        public ThingOwner GetDirectlyHeldThings()
        {
            return innerContainer;
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
        }

        // ---------------------------------------------------------------------------------
        // Lifecycle
        // ---------------------------------------------------------------------------------

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);

            if (!respawningAfterLoad && !initialized)
            {
                // A brand-new statue. A reinstalled one keeps its state.
                stage = 0;
                charges = MaxCharges;
                rechargeTicks = 0;
                mode = RescueMode.Auto;
                rescueSlaves = true;
                rescueAnimals = true;
                pendingStage = -1;
                initialized = true;
            }

            // Materials left over without an upgrade to go to (a repaired save): give them back.
            // After a load, wait until the map has finished loading before placing things.
            if (pendingStage == -1 && innerContainer.Count > 0)
            {
                if (respawningAfterLoad)
                {
                    LongEventHandler.ExecuteWhenFinished(DropOrphanedMaterials);
                }
                else
                {
                    DropOrphanedMaterials();
                }
            }
        }

        private void DropOrphanedMaterials()
        {
            if (Spawned && pendingStage == -1 && innerContainer.Count > 0)
            {
                innerContainer.TryDropAll(Position, Map, ThingPlaceMode.Near);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref stage, "stage", 0);
            Scribe_Values.Look(ref charges, "charges", 0);
            Scribe_Values.Look(ref rechargeTicks, "rechargeTicks", 0);
            Scribe_Values.Look(ref mode, "mode", RescueMode.Auto);
            Scribe_Values.Look(ref rescueSlaves, "rescueSlaves", true);
            Scribe_Values.Look(ref rescueAnimals, "rescueAnimals", true);
            Scribe_Values.Look(ref pendingStage, "pendingStage", -1);
            Scribe_Deep.Look(ref innerContainer, "innerContainer", this);
            Scribe_Values.Look(ref initialized, "initialized", false);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                RepairState();
            }
        }

        /// <summary>Brings loaded state back inside the invariants in data-model.md.</summary>
        private void RepairState()
        {
            if (innerContainer == null)
            {
                innerContainer = new ThingOwner<Thing>(this);
            }

            RescueStatueExtension ext = Ext;
            stage = ClampStage(stage, ext);

            int max = MaxCharges;
            if (charges < 0)
            {
                charges = 0;
            }
            else if (charges > max)
            {
                charges = max;
            }

            if (rechargeTicks < 0 || charges >= max)
            {
                rechargeTicks = 0;
            }

            if (pendingStage != -1 && (pendingStage != stage + 1 || pendingStage > LastStage))
            {
                // Delivered materials, if any, are dropped on the next spawn.
                pendingStage = -1;
            }
        }

        private static int ClampStage(int value, RescueStatueExtension ext)
        {
            int last = ext?.stages == null || ext.stages.Count == 0 ? 0 : ext.LastStageIndex;
            if (value < 0)
            {
                return 0;
            }

            return value > last ? last : value;
        }
    }
}
