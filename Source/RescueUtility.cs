using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace RescueStatue
{
    /// <summary>
    /// The rules of a rescue: who is eligible, who is close to death, where a rescued pawn lands,
    /// and the move itself. No state. A rescue only moves the pawn: it never touches hediffs,
    /// needs or equipment (constitution IV).
    /// </summary>
    public static class RescueUtility
    {
        /// <summary>How far out from the footprint the fallback landing search looks (research R7).
        /// A technical search limit, not a gameplay number.</summary>
        private const int LandingSearchRadius = 30;

        /// <summary>Allowance for float rounding when comparing health to the threshold.</summary>
        private const float HealthEpsilon = 0.0001f;

        private static readonly List<IntVec3> tmpCells = new List<IntVec3>();

        // -------------------------------------------------------------------------------------
        // Close to death (research R6, FR-007)
        // -------------------------------------------------------------------------------------

        /// <summary>
        /// True when the pawn's overall health (as on the Health tab) is at or below the
        /// given <c>healthThreshold</c> (the statue's own auto threshold), or the pawn is bleeding and the game's own
        /// estimate says they will bleed to death in less than <c>bleedOutHoursThreshold</c> hours.
        /// </summary>
        public static bool IsCloseToDeath(Pawn p, RescueStatueExtension ext, float healthThreshold)
        {
            if (p?.health == null || ext == null || p.Dead)
            {
                return false;
            }

            if (p.health.summaryHealth.SummaryHealthPercent <= healthThreshold + HealthEpsilon)
            {
                return true;
            }

            if (p.health.hediffSet.BleedRateTotal > 0f)
            {
                float limitTicks = ext.bleedOutHoursThreshold * GenDate.TicksPerHour;
                return HealthUtility.TicksUntilDeathDueToBloodLoss(p) < limitTicks;
            }

            return false;
        }

        // -------------------------------------------------------------------------------------
        // Eligibility (research R4, FR-004, FR-005, FR-009)
        // -------------------------------------------------------------------------------------

        /// <summary>
        /// Whether the statue may rescue this pawn. <paramref name="manual"/> is true for a pick made
        /// with the Rescue ability: that ignores the auto-only rules (skip radius, and later the
        /// toggles and the bed rule).
        /// </summary>
        public static bool IsEligible(Pawn p, Building_RescueStatue s, bool manual)
        {
            // Step 1: downed, alive and lying on the statue's own map. A carried pawn, or one in a
            // pod, casket or caravan, is not spawned, so it never gets past this.
            if (p == null || s == null || p.Dead || !p.Spawned || !s.Spawned || p.Map != s.Map || !p.Downed)
            {
                return false;
            }

            // Step 2: the pawn's kind. Anything that isn't one of the colony's own is never eligible.
            if (!IsEligibleKind(p, s, manual))
            {
                return false;
            }

            // Step 3: auto mode only.
            if (!manual)
            {
                // A pawn already in the landing area doesn't need a charge spent on them.
                if (IsWithinAutoSkipRadius(p, s))
                {
                    return false;
                }

                // A pawn lying in anything that counts as a bed is already being looked after.
                if (IsInBed(p))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// The kind check of research R4: slaves (Ideology), free colonists and colony animals.
        /// Auto mode also honours the slave and animal toggles; manual mode ignores them.
        /// </summary>
        private static bool IsEligibleKind(Pawn p, Building_RescueStatue s, bool manual)
        {
            // Colony mechs and mutants are out (research R4, literal reading).
            if (p.RaceProps == null || p.RaceProps.IsMechanoid || p.IsMutant)
            {
                return false;
            }

            // Slave first, because IsColonist is true for some slaves.
            if (ModsConfig.IdeologyActive && p.IsSlaveOfColony)
            {
                return manual || s.RescueSlaves;
            }

            // Colonist: a free, non-slave colonist. Quest lodgers count as guests.
            if (p.IsFreeNonSlaveColonist && !p.IsQuestLodger())
            {
                return true;
            }

            // Colony animal.
            if (p.RaceProps != null && p.RaceProps.Animal && p.Faction == Faction.OfPlayer)
            {
                return manual || s.RescueAnimals;
            }

            return false;
        }

        /// <summary>
        /// True when the pawn is in a bed or on anything that counts as one: beds, hospital beds,
        /// sleeping spots, animal beds and animal sleeping spots (research R5).
        /// </summary>
        public static bool IsInBed(Pawn p)
        {
            if (p == null)
            {
                return false;
            }

            if (RestUtility.CurrentBed(p) != null)
            {
                return true;
            }

            if (!p.Spawned)
            {
                return false;
            }

            List<Thing> things = p.Map.thingGrid.ThingsListAtFast(p.Position);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is Building_Bed)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>True when the pawn is within the extension's <c>autoSkipRadius</c> cells of the
        /// statue's footprint, counted straight out from its edge (diagonals count as one).</summary>
        public static bool IsWithinAutoSkipRadius(Pawn p, Building_RescueStatue s)
        {
            RescueStatueExtension ext = s.Ext;
            float radius = ext?.autoSkipRadius ?? 0f;
            return DistanceToFootprint(s.OccupiedRect(), p.Position) <= radius;
        }

        /// <summary>Cells between a cell and the nearest cell of the rect, diagonals counting as one.
        /// 0 inside the rect, 1 for the cells touching it.</summary>
        public static int DistanceToFootprint(CellRect rect, IntVec3 c)
        {
            int dx = Mathf.Max(rect.minX - c.x, 0, c.x - rect.maxX);
            int dz = Mathf.Max(rect.minZ - c.z, 0, c.z - rect.maxZ);
            return Mathf.Max(dx, dz);
        }

        // -------------------------------------------------------------------------------------
        // Landing cell (research R7, FR-014)
        // -------------------------------------------------------------------------------------

        /// <summary>
        /// A random free, standable cell touching the footprint; otherwise the nearest free,
        /// standable cell that can be walked to from a cell next to the statue. False when there is
        /// none (for example a statue walled in on every side).
        /// </summary>
        public static bool TryFindLandingCell(Building_RescueStatue s, out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (s == null || !s.Spawned)
            {
                return false;
            }

            Map map = s.Map;

            // 1. A random free cell touching the footprint.
            tmpCells.Clear();
            foreach (IntVec3 c in GenAdj.CellsAdjacent8Way(s))
            {
                if (IsFreeLandingCell(c, map))
                {
                    tmpCells.Add(c);
                }
            }

            if (tmpCells.Count > 0)
            {
                cell = tmpCells.RandomElement();
                tmpCells.Clear();
                return true;
            }

            // 2. The nearest free cell that can be walked to from a standable cell next to the statue.
            IntVec3 start = IntVec3.Invalid;
            foreach (IntVec3 c in GenAdj.CellsAdjacent8Way(s))
            {
                if (c.InBounds(map) && c.Standable(map))
                {
                    start = c;
                    break;
                }
            }

            if (!start.IsValid)
            {
                return false;
            }

            CellRect footprint = s.OccupiedRect();
            Vector3 center = footprint.CenterVector3;
            TraverseParms traverse = TraverseParms.For(TraverseMode.PassDoors);
            for (int r = 2; r <= LandingSearchRadius; r++)
            {
                IntVec3 best = IntVec3.Invalid;
                float bestDistance = float.MaxValue;
                foreach (IntVec3 c in footprint.ExpandedBy(r).EdgeCells)
                {
                    if (!IsFreeLandingCell(c, map) || !map.reachability.CanReach(start, c, PathEndMode.OnCell, traverse))
                    {
                        continue;
                    }

                    float distance = (c.ToVector3Shifted() - center).sqrMagnitude;
                    if (distance < bestDistance)
                    {
                        best = c;
                        bestDistance = distance;
                    }
                }

                if (best.IsValid)
                {
                    cell = best;
                    return true;
                }
            }

            return false;
        }

        private static bool IsFreeLandingCell(IntVec3 c, Map map)
        {
            return c.InBounds(map) && c.Standable(map) && !c.Fogged(map) && c.GetFirstPawn(map) == null;
        }

        // -------------------------------------------------------------------------------------
        // The rescue (research R7, R12, FR-014 to FR-017)
        // -------------------------------------------------------------------------------------

        /// <summary>
        /// Moves the pawn to a landing cell next to the statue, with a flash, a sound and a message.
        /// Returns true only when the pawn was moved; the caller spends the charge. Never touches the
        /// pawn's health, needs or equipment, and sends no letter.
        /// </summary>
        public static bool DoRescue(Building_RescueStatue s, Pawn p)
        {
            if (s == null || p == null || !s.Spawned || !p.Spawned || p.Map != s.Map)
            {
                return false;
            }

            if (!TryFindLandingCell(s, out IntVec3 cell))
            {
                return false;
            }

            Map map = s.Map;
            p.pather?.StopDead();
            p.Position = cell;
            p.Notify_Teleported(true, true);

            // Flash and sound where the pawn appears; nothing where they vanished from.
            FleckMaker.Static(cell, map, FleckDefOf.ExplosionFlash, 3f);
            FleckMaker.ThrowLightningGlow(cell.ToVector3Shifted(), map, 2f);
            SoundDefOf.EnergyShield_Reset?.PlayOneShot(new TargetInfo(cell, map));

            Messages.Message("RescueStatue_Rescued".Translate(p.LabelShort), new LookTargets(p), MessageTypeDefOf.PositiveEvent);
            return true;
        }

        // -------------------------------------------------------------------------------------
        // Auto targets (research R6)
        // -------------------------------------------------------------------------------------

        /// <summary>
        /// Fills <paramref name="into"/> with the colony's downed pawns on the statue's map that auto
        /// mode should rescue, lowest overall health first, ties broken by thing ID.
        /// </summary>
        public static void CollectAutoTargets(Building_RescueStatue s, List<Pawn> into)
        {
            into.Clear();
            if (s == null || !s.Spawned)
            {
                return;
            }

            RescueStatueExtension ext = s.Ext;
            var pawns = s.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn p = pawns[i];
                try
                {
                    if (p.Downed && IsEligible(p, s, manual: false) && IsCloseToDeath(p, ext, s.AutoThreshold))
                    {
                        // Read the health now, so the sort below touches no pawn and cannot throw.
                        sortHealth[p] = p.health.summaryHealth.SummaryHealthPercent;
                        into.Add(p);
                    }
                }
                catch (Exception e)
                {
                    WarnPawn(p, e);
                }
            }

            into.Sort(CompareByHealth);
            sortHealth.Clear();
        }

        /// <summary>Health read per pawn during collection; reused so nothing is allocated per tick.</summary>
        private static readonly Dictionary<Pawn, float> sortHealth = new Dictionary<Pawn, float>();

        /// <summary>Logs a warning once per pawn when another mod's data makes a pawn unreadable.</summary>
        internal static void WarnPawn(Pawn p, Exception e)
        {
            int id = p?.thingIDNumber ?? 0;
            Log.WarningOnce($"[Rescue Statue] Skipping pawn {p?.LabelShort ?? "?"} ({p?.ThingID ?? "?"}) in the auto check: {e}", id ^ 0x5E5C0E);
        }

        private static int CompareByHealth(Pawn a, Pawn b)
        {
            int byHealth = sortHealth[a].CompareTo(sortHealth[b]);
            return byHealth != 0 ? byHealth : a.thingIDNumber.CompareTo(b.thingIDNumber);
        }
    }
}
