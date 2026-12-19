using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RescueStatue
{
    /// <summary>
    /// Sends colonists to haul upgrade materials into the statue (research R9). Uses the base
    /// game's HaulToContainer job, which puts the stack into the statue's container and tells it
    /// (INotifyHauledTo) so the upgrade can be installed.
    /// </summary>
    public class WorkGiver_HaulToRescueStatue : WorkGiver_Scanner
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
                if (t is Building_RescueStatue statue && statue.PendingStage != -1)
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
                if (statues[i] is Building_RescueStatue statue && statue.PendingStage != -1)
                {
                    return false;
                }
            }

            return true;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return t is Building_RescueStatue statue
                && statue.Spawned
                && statue.PendingStage != -1
                && t.Faction == pawn.Faction
                && !t.IsForbidden(pawn)
                && !t.IsBurning()
                && pawn.CanReserve(t, 1, -1, null, forced)
                && FindNeededStack(pawn, statue, out _, out _);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Building_RescueStatue statue) || !FindNeededStack(pawn, statue, out Thing stack, out int needed))
            {
                return null;
            }

            Job job = JobMaker.MakeJob(JobDefOf.HaulToContainer, stack, statue);
            job.count = System.Math.Min(needed, stack.stackCount);
            job.haulMode = HaulMode.ToContainer;
            return job;
        }

        /// <summary>The closest reachable, unforbidden, unreserved stack of a material the statue still needs.</summary>
        private static bool FindNeededStack(Pawn pawn, Building_RescueStatue statue, out Thing stack, out int needed)
        {
            stack = null;
            needed = 0;
            foreach (ThingDef material in statue.StillNeededDefs())
            {
                Thing found = GenClosest.ClosestThingReachable(
                    pawn.Position,
                    pawn.Map,
                    ThingRequest.ForDef(material),
                    PathEndMode.ClosestTouch,
                    TraverseParms.For(pawn),
                    9999f,
                    x => !x.IsForbidden(pawn) && pawn.CanReserve(x));
                if (found != null)
                {
                    stack = found;
                    needed = statue.StillNeeded(material);
                    return true;
                }
            }

            return false;
        }
    }
}
