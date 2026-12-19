using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RescueStatue
{
    /// <summary>
    /// Allows only one Rescue Statue per map (FR-002, research R11). A map that already has a statue,
    /// or an install blueprint (or a build blueprint or frame) for one, refuses a second. The thing
    /// being moved (<c>thingToIgnore</c>) doesn't count, so the one statue can be moved on its map.
    /// Only player placement is blocked.
    /// </summary>
    public class PlaceWorker_OnePerMap : PlaceWorker
    {
        public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing thingToIgnore = null, Thing thing = null)
        {
            if (map == null || !(checkingDef is ThingDef def))
            {
                return true;
            }

            List<Thing> statues = map.listerThings.ThingsOfDef(def);
            for (int i = 0; i < statues.Count; i++)
            {
                if (statues[i] != thingToIgnore)
                {
                    return "RescueStatue_OnePerMap".Translate();
                }
            }

            List<Thing> blueprints = map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint);
            for (int i = 0; i < blueprints.Count; i++)
            {
                Thing blueprint = blueprints[i];
                if (blueprint == thingToIgnore)
                {
                    continue;
                }

                if (blueprint is Blueprint_Install install)
                {
                    Thing target = install.ThingToInstall;
                    if (target != null && target != thingToIgnore && target.def == def)
                    {
                        return "RescueStatue_OnePerMap".Translate();
                    }
                }
                else if (blueprint.def.entityDefToBuild == def)
                {
                    return "RescueStatue_OnePerMap".Translate();
                }
            }

            List<Thing> frames = map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame);
            for (int i = 0; i < frames.Count; i++)
            {
                if (frames[i] != thingToIgnore && frames[i].def.entityDefToBuild == def)
                {
                    return "RescueStatue_OnePerMap".Translate();
                }
            }

            return true;
        }
    }
}
