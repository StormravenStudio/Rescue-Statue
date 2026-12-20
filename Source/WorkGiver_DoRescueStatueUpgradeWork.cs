using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RescueStatue
{
    /// <summary>
    /// Sends a colonist (Construction work) to do the upgrade work on a statue whose materials are
    /// all delivered (FR-028).
    /// </summary>
    public class WorkGiver_DoRescueStatueUpgradeWork : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            if (pawn?.Map == null)
            {
                yield break;
            }

            foreach (Thing t in pawn.Map.listerThings.ThingsOfDef(RescueStatueDefOf.RescueStatue))
            {
                if (t is Building_RescueStatue statue && NeedsWork(statue))
                {
                    yield return statue;
                }
            }
        }

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (pawn?.Map == null)
            {
                return true;
            }

            List<Thing> statues = pawn.Map.listerThings.ThingsOfDef(RescueStatueDefOf.RescueStatue);
            for (int i = 0; i < statues.Count; i++)
            {
                if (statues[i] is Building_RescueStatue statue && NeedsWork(statue))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool NeedsWork(Building_RescueStatue statue)
        {
            return statue.Spawned && statue.PendingStage != -1 && statue.MaterialsDelivered && statue.UpgradeWorkLeft > 0f;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return t is Building_RescueStatue statue
                && NeedsWork(statue)
                && t.Faction == pawn.Faction
                && !t.IsForbidden(pawn)
                && !t.IsBurning()
                && pawn.CanReserveAndReach(t, PathEndMode.Touch, pawn.NormalMaxDanger(), 1, -1, null, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return HasJobOnThing(pawn, t, forced) ? JobMaker.MakeJob(RescueStatueDefOf.RescueStatue_DoUpgradeWork, t) : null;
        }
    }
}
