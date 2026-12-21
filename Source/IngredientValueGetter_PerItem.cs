using RimWorld;
using Verse;

namespace RescueStatue
{
    /// <summary>
    /// Counts every ingredient per item, whatever it is. The vanilla getter (volume) turns 500 silver
    /// (a smallVolume stuff, 0.1 per unit) into 5000; this one asks for exactly the listed count.
    /// Set on the statue's recipes at startup by <see cref="RescueStatueMod"/>.
    /// </summary>
    public class IngredientValueGetter_PerItem : IngredientValueGetter
    {
        public override float ValuePerUnitOf(ThingDef t)
        {
            return 1f;
        }

        public override string BillRequirementsDescription(RecipeDef r, IngredientCount ing)
        {
            return ing.GetBaseCount() + "x " + ing.filter.Summary;
        }

        public override string ExtraDescriptionLine(RecipeDef r)
        {
            return null;
        }
    }
}
