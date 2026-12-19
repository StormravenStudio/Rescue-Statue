using Verse;

namespace RescueStatue
{
    /// <summary>
    /// Allows only one Rescue Statue per map. Stub for now: allows everything.
    /// The one-per-map rule is filled in by task T029.
    /// </summary>
    public class PlaceWorker_OnePerMap : PlaceWorker
    {
        public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing thingToIgnore = null, Thing thing = null)
        {
            return true;
        }
    }
}
