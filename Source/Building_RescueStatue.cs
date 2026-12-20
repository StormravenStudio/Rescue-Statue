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

    /// <summary>The gauge button; its own class so tests can tell it from the other buttons.</summary>
    public class Command_AutoThreshold : Command_Action
    {
    }

    /// <summary>
    /// The Rescue Statue. Holds all of its state (stage, charges, recharge progress, mode,
    /// toggles, upgrade in progress and delivered materials) and saves it in ExposeData.
    /// All numbers come from the def's <see cref="RescueStatueExtension"/>.
    /// </summary>
    public class Building_RescueStatue : Building_Art, IThingHolder, INotifyHauledTo
    {
        private int stage;
        private int charges;
        private int rechargeTicks;
        private RescueMode mode = RescueMode.Auto;
        private bool rescueSlaves = true;
        private bool rescueAnimals = true;
        private int pendingStage = -1;

        /// <summary>Raw upgrade work done on the pending upgrade (kept through saves and packing up).</summary>
        private float upgradeWorkDone;

        /// <summary>This statue's auto threshold (0..1). Negative means unset (an old save): the def default.</summary>
        private float autoThreshold = -1f;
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

        /// <summary>Lowest auto threshold the def allows (0..1).</summary>
        public float AutoThresholdMin => Ext?.autoThresholdMin ?? 0.05f;

        /// <summary>Highest auto threshold the def allows (0..1).</summary>
        public float AutoThresholdMax => Ext?.autoThresholdMax ?? 0.50f;

        /// <summary>
        /// Auto mode rescues a pawn whose overall health is at or below this (0..1). Setting it clamps
        /// to the def's limits; unset, it is the def's default.
        /// </summary>
        public float AutoThreshold
        {
            get
            {
                float value = autoThreshold < 0f ? (Ext?.healthThreshold ?? 0.25f) : autoThreshold;
                return Mathf.Clamp(value, AutoThresholdMin, AutoThresholdMax);
            }
            set => autoThreshold = Mathf.Clamp(value, AutoThresholdMin, AutoThresholdMax);
        }

        /// <summary>The auto threshold in whole percents (what the button and window show).</summary>
        public int AutoThresholdPercent => Mathf.RoundToInt(AutoThreshold * 100f);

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
                try
                {
                    TrySpendChargeFor(tmpAutoTargets[i]);
                }
                catch (System.Exception e)
                {
                    RescueUtility.WarnPawn(tmpAutoTargets[i], e);
                }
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

            if (mode == RescueMode.Auto)
            {
                yield return new Command_AutoThreshold
                {
                    defaultLabel = "RescueStatue_Command_AutoThreshold".Translate(AutoThresholdPercent + "%"),
                    defaultDesc = "RescueStatue_Command_AutoThresholdDesc".Translate(),
                    icon = RescueStatueTex.AutoThreshold,
                    action = () => Find.WindowStack.Add(new Dialog_AutoThreshold(this)),
                };
            }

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

            if (pendingStage == -1 && stage < LastStage)
            {
                RescueStatueStage next = Ext.stages[stage + 1];
                string cost = CostText(next);
                yield return new Command_Action
                {
                    defaultLabel = "RescueStatue_Command_Upgrade".Translate(next.labelKey.Translate(), cost),
                    defaultDesc = "RescueStatue_Command_UpgradeDesc".Translate(next.labelKey.Translate(), cost),
                    icon = RescueStatueTex.Upgrade,
                    action = OrderUpgrade,
                };
            }

            if (pendingStage != -1)
            {
                yield return new Command_Action
                {
                    defaultLabel = "RescueStatue_Command_CancelUpgrade".Translate(),
                    defaultDesc = "RescueStatue_Command_CancelUpgradeDesc".Translate(),
                    icon = RescueStatueTex.CancelUpgrade,
                    action = CancelUpgrade,
                };
            }

            if (Prefs.DevMode)
            {
                if (pendingStage != -1 && MaterialsDelivered)
                {
                    yield return new Command_Action
                    {
                        defaultLabel = "DEV: finish upgrade work",
                        defaultDesc = "DEV: Does all the work left on the upgrade, so it is installed now.",
                        action = () => DoUpgradeWork(UpgradeWorkLeft),
                    };
                }

                yield return new Command_Action
                {
                    defaultLabel = "DEV: Refill / empty charges",
                    defaultDesc = "DEV: Sets the charges to the maximum, or to 0 when already full.",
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
            RescueStatueStage pending = PendingStageDef;
            if (pending != null && MaterialsDelivered)
            {
                // Work line: the name is capitalised by hand for the same reason as below.
                int percent = Mathf.Clamp(Mathf.FloorToInt(100f * upgradeWorkDone / System.Math.Max(1f, pending.upgradeWork)), 0, 100);
                lines.Add("RescueStatue_Inspect_UpgradeWork".Translate().ToString()
                    .Replace("{0}", pending.labelKey.Translate().ToString().CapitalizeFirst())
                    .Replace("{1}", percent.ToString()));
            }
            else if (pending != null)
            {
                // Filled in by hand: the formatted Translate(args) overload capitalises the first letter
                // after a colon, which would turn the contract's "still needs" into "Still needs".
                lines.Add("RescueStatue_Inspect_UpgradeNeeds".Translate().ToString()
                    .Replace("{0}", pending.labelKey.Translate().ToString())
                    .Replace("{1}", StillNeededText(pending)));
            }

            return string.Join("\n", lines);
        }

        // ---------------------------------------------------------------------------------
        // Ticking (research R3)
        // ---------------------------------------------------------------------------------

        public override void TickRare()
        {
            // Our own work first, so an exception thrown by another mod's comp in base.TickRare()
            // can't stop it.
            if (Spawned)
            {
                // (Packed up, held by a MinifiedThing: no recharge, no upgrade work, research R3.)
                TryInstallUpgrade();
                TickRecharge();
                DoAutoCheck();
            }

            base.TickRare();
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
        // Upgrades (FR-021 to FR-024, research R9)
        // ---------------------------------------------------------------------------------

        /// <summary>Orders the next upgrade. Does nothing if one is pending already or there is none left.</summary>
        public void OrderUpgrade()
        {
            if (pendingStage != -1 || stage >= LastStage)
            {
                return;
            }

            pendingStage = stage + 1;
        }

        /// <summary>Cancels the pending upgrade and drops what was delivered next to the statue.</summary>
        public void CancelUpgrade()
        {
            if (pendingStage == -1)
            {
                return;
            }

            DropDeliveredMaterials();
            pendingStage = -1;
            upgradeWorkDone = 0f;
        }

        /// <summary>Raw work done on the pending upgrade (0 if none is pending).</summary>
        public float UpgradeWorkDone => upgradeWorkDone;

        /// <summary>True when an upgrade is pending and every cost line is fully delivered.</summary>
        public bool MaterialsDelivered
        {
            get
            {
                RescueStatueStage pending = PendingStageDef;
                if (pending?.upgradeCost == null)
                {
                    return false;
                }

                foreach (ThingDefCountClass cost in pending.upgradeCost)
                {
                    if (StillNeeded(cost.thingDef) > 0)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>Raw work still to do on the pending upgrade (0 if none is pending).</summary>
        public float UpgradeWorkLeft
        {
            get
            {
                RescueStatueStage pending = PendingStageDef;
                return pending == null ? 0f : Mathf.Max(0f, pending.upgradeWork - upgradeWorkDone);
            }
        }

        /// <summary>
        /// Adds raw upgrade work. Counts only once every material is delivered; installs the upgrade
        /// when the work is done.
        /// </summary>
        public void DoUpgradeWork(float amount)
        {
            if (amount <= 0f || PendingStageDef == null || !MaterialsDelivered)
            {
                return;
            }

            upgradeWorkDone += amount;
            TryInstallUpgrade();
        }

        /// <summary>The stage table row of the pending upgrade, or null if none is pending.</summary>
        public RescueStatueStage PendingStageDef
        {
            get
            {
                RescueStatueExtension ext = Ext;
                if (pendingStage < 0 || ext?.stages == null || pendingStage >= ext.stages.Count)
                {
                    return null;
                }

                return ext.stages[pendingStage];
            }
        }

        /// <summary>How much of this material the pending upgrade still needs (0 if none is pending).</summary>
        public int StillNeeded(ThingDef thingDef)
        {
            RescueStatueStage pending = PendingStageDef;
            if (pending?.upgradeCost == null || thingDef == null)
            {
                return 0;
            }

            int needed = 0;
            foreach (ThingDefCountClass cost in pending.upgradeCost)
            {
                if (cost.thingDef == thingDef)
                {
                    needed += cost.count;
                }
            }

            int left = needed - innerContainer.TotalStackCountOfDef(thingDef);
            return left < 0 ? 0 : left;
        }

        /// <summary>The materials of the pending upgrade that are not fully delivered yet.</summary>
        public IEnumerable<ThingDef> StillNeededDefs()
        {
            RescueStatueStage pending = PendingStageDef;
            if (pending?.upgradeCost == null)
            {
                yield break;
            }

            foreach (ThingDefCountClass cost in pending.upgradeCost)
            {
                if (cost.thingDef != null && StillNeeded(cost.thingDef) > 0)
                {
                    yield return cost.thingDef;
                }
            }
        }

        /// <summary>"500 silver": the whole cost of a stage.</summary>
        private static string CostText(RescueStatueStage st)
        {
            var parts = new List<string>();
            if (st?.upgradeCost != null)
            {
                foreach (ThingDefCountClass cost in st.upgradeCost)
                {
                    if (cost.thingDef == null)
                    {
                        continue;
                    }

                    parts.Add("RescueStatue_CostLine".Translate(cost.count, cost.thingDef.label).Resolve());
                }
            }

            return string.Join(", ", parts);
        }

        /// <summary>"320 silver": what the given pending stage still needs.</summary>
        private string StillNeededText(RescueStatueStage st)
        {
            var parts = new List<string>();
            if (st?.upgradeCost != null)
            {
                foreach (ThingDefCountClass cost in st.upgradeCost)
                {
                    int left = StillNeeded(cost.thingDef);
                    if (cost.thingDef != null && left > 0)
                    {
                        parts.Add("RescueStatue_CostLine".Translate(left, cost.thingDef.label).Resolve());
                    }
                }
            }

            return string.Join(", ", parts);
        }

        public void Notify_HauledTo(Pawn hauler, Thing thing, int count)
        {
            TryInstallUpgrade();
        }

        /// <summary>
        /// Installs the pending upgrade once every cost line is fully delivered: the materials are
        /// used up, the stage goes up, one charge is added now and the recharge progress carries over.
        /// </summary>
        public bool TryInstallUpgrade()
        {
            RescueStatueStage pending = PendingStageDef;
            if (pending?.upgradeCost == null)
            {
                return false;
            }

            if (!MaterialsDelivered || upgradeWorkDone < pending.upgradeWork)
            {
                return false;
            }

            // Use up exactly the cost; anything extra goes next to the statue.
            foreach (ThingDefCountClass cost in pending.upgradeCost)
            {
                if (cost.thingDef == null)
                {
                    continue;
                }

                int toTake = cost.count;
                while (toTake > 0)
                {
                    Thing held = null;
                    for (int i = 0; i < innerContainer.Count; i++)
                    {
                        if (innerContainer[i].def == cost.thingDef)
                        {
                            held = innerContainer[i];
                            break;
                        }
                    }

                    if (held == null)
                    {
                        break;
                    }

                    Thing taken = innerContainer.Take(held, Mathf.Min(toTake, held.stackCount));
                    toTake -= taken.stackCount;
                    taken.Destroy();
                }
            }

            DropDeliveredMaterials();
            stage = pendingStage;
            pendingStage = -1;
            upgradeWorkDone = 0f;
            charges = Mathf.Min(charges + 1, MaxCharges);
            if (charges >= MaxCharges)
            {
                rechargeTicks = 0;
            }

            if (Spawned)
            {
                DirtyMapMesh(Map);
                Messages.Message("RescueStatue_UpgradeInstalled".Translate(pending.labelKey.Translate()), new LookTargets(this), MessageTypeDefOf.PositiveEvent);
            }

            return true;
        }

        private void DropDeliveredMaterials()
        {
            if (innerContainer.Count > 0 && Spawned)
            {
                innerContainer.TryDropAll(Position, Map, ThingPlaceMode.Near);
            }
        }

        // ---------------------------------------------------------------------------------
        // Look per stage (research R8)
        // ---------------------------------------------------------------------------------

        private Graphic[] stageGraphics;

        public override Graphic Graphic
        {
            get
            {
                RescueStatueExtension ext = Ext;
                if (ext?.stages == null || ext.stages.Count == 0)
                {
                    return base.Graphic;
                }

                if (stageGraphics == null || stageGraphics.Length != ext.stages.Count)
                {
                    stageGraphics = new Graphic[ext.stages.Count];
                }

                int index = ClampStage(stage, ext);
                if (stageGraphics[index] == null)
                {
                    string path = ext.stages[index].texPath;
                    if (path.NullOrEmpty())
                    {
                        return base.Graphic;
                    }

                    stageGraphics[index] = GraphicDatabase.Get<Graphic_Single>(path, ShaderDatabase.Cutout, def.graphicData.drawSize, Color.white);
                }

                return stageGraphics[index];
            }
        }

        // ---------------------------------------------------------------------------------
        // Charge wisps (FR-030): drawing only
        // ---------------------------------------------------------------------------------

        /// <summary>Size of a wisp in world cells, before the flicker.</summary>
        private const float WispSize = 0.5f;

        /// <summary>
        /// The spots a wisp is drawn at right now (see <see cref="WispSpots"/>): one per ready charge,
        /// none when the statue is not on a map (packed up, in a caravan). The drawing loops over this.
        /// </summary>
        public IReadOnlyList<int> WispSpotIndices => Spawned ? WispSpots.SpotsFor(charges) : System.Array.Empty<int>();

        /// <summary>
        /// Real-time drawing: only the wisps. The def uses MapMeshAndRealTime, and the statue's own
        /// picture is already printed into the map mesh (Print uses the Graphic property above), so
        /// calling base.DrawAt would draw it a second time.
        /// </summary>
        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            DrawWisps(drawLoc);
        }

        private void DrawWisps(Vector3 drawLoc)
        {
            IReadOnlyList<int> spots = WispSpotIndices;
            if (spots.Count == 0)
            {
                return;
            }

            Vector2 drawSize = def.graphicData?.drawSize ?? new Vector2(2.6f, 2.6f);
            float y = AltitudeLayer.BuildingOnTop.AltitudeFor();
            float time = Time.time;
            for (int i = 0; i < spots.Count; i++)
            {
                int spot = spots[i];
                Vector2 offset = WispSpots.OffsetOf(spot);

                // A slow size change, a different phase and speed for each spot.
                float wave = Mathf.Sin((time * (1.7f + 0.23f * spot)) + (spot * 1.9f));
                float scale = WispSize * (1f + 0.10f * wave);
                var pos = new Vector3(drawLoc.x + (offset.x * drawSize.x), y, drawLoc.z + (offset.y * drawSize.y));
                var matrix = Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(scale, 1f, scale));
                Graphics.DrawMesh(MeshPool.plane10, matrix, RescueStatueTex.Wisp, 0);
            }
        }

        // ---------------------------------------------------------------------------------
        // Destroy / deconstruct (FR-022)
        // ---------------------------------------------------------------------------------

        public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
        {
            // Done before the base call, while the map and position still exist. Packing the statue
            // up despawns it without destroying it, so its container stays inside.
            if (Spawned)
            {
                Map map = Map;
                IntVec3 cell = Position;
                DropDeliveredMaterials();

                if (mode == DestroyMode.Deconstruct)
                {
                    DropInstalledUpgradeRefund(map, cell);
                }
            }

            base.Destroy(mode);
        }

        private void DropInstalledUpgradeRefund(Map map, IntVec3 cell)
        {
            RescueStatueExtension ext = Ext;
            if (ext?.stages == null)
            {
                return;
            }

            int last = ClampStage(stage, ext);
            for (int i = 1; i <= last; i++)
            {
                if (ext.stages[i].upgradeCost == null)
                {
                    continue;
                }

                foreach (ThingDefCountClass cost in ext.stages[i].upgradeCost)
                {
                    if (cost.thingDef == null)
                    {
                        continue;
                    }

                    int amount = GenMath.RoundRandom(cost.count * def.resourcesFractionWhenDeconstructed);
                    while (amount > 0)
                    {
                        Thing refund = ThingMaker.MakeThing(cost.thingDef);
                        refund.stackCount = Mathf.Min(amount, cost.thingDef.stackLimit);
                        amount -= refund.stackCount;
                        GenPlace.TryPlaceThing(refund, cell, map, ThingPlaceMode.Near);
                    }
                }
            }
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
                upgradeWorkDone = 0f;
                autoThreshold = -1f;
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
            Scribe_Values.Look(ref autoThreshold, "autoThreshold", -1f);
            Scribe_Values.Look(ref upgradeWorkDone, "upgradeWorkDone", 0f);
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

            // Unset (a save from before the setting existed) stays unset and reads as the def default;
            // anything else is brought into the def's limits.
            if (autoThreshold >= 0f)
            {
                autoThreshold = Mathf.Clamp(autoThreshold, AutoThresholdMin, AutoThresholdMax);
            }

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

            if (pendingStage == -1 || upgradeWorkDone < 0f)
            {
                upgradeWorkDone = 0f;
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
