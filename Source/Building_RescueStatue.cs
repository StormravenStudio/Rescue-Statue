using System.Collections.Generic;
using RimWorld;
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
