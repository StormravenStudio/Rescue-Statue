using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RescueStatue
{
    /// <summary>
    /// Walks to the statue and does its upgrade work, tick by tick, at the same rate and for the same
    /// Construction experience as the vanilla finish-frame job (ConstructionSpeed x 1.7 per tick,
    /// 0.25 experience per tick). The statue keeps the work, so interrupting loses nothing.
    /// </summary>
    public class JobDriver_DoRescueStatueUpgradeWork : JobDriver
    {
        private const float WorkPerSpeed = 1.7f;
        private const float XpPerTick = 0.25f;

        private Building_RescueStatue Statue => job.GetTarget(TargetIndex.A).Thing as Building_RescueStatue;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.GetTarget(TargetIndex.A), job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() => Statue == null || Statue.PendingStage == -1 || !Statue.MaterialsDelivered);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil work = ToilMaker.MakeToil("DoUpgradeWork");
            work.initAction = () => pawn.pather.StopDead();
            work.tickAction = () =>
            {
                Building_RescueStatue statue = Statue;
                pawn.rotationTracker.FaceTarget(statue);
                float speed = pawn.GetStatValue(StatDefOf.ConstructionSpeed) * WorkPerSpeed;
                pawn.skills?.Learn(SkillDefOf.Construction, XpPerTick);
                statue.DoUpgradeWork(speed);
                if (statue.PendingStage == -1 || statue.UpgradeWorkLeft <= 0f)
                {
                    ReadyForNextToil();
                }
            };
            work.defaultCompleteMode = ToilCompleteMode.Never;
            work.WithProgressBar(TargetIndex.A, () =>
            {
                Building_RescueStatue statue = Statue;
                RescueStatueStage pending = statue?.PendingStageDef;
                return pending == null || pending.upgradeWork <= 0f ? 1f : statue.UpgradeWorkDone / pending.upgradeWork;
            });
            work.activeSkill = () => SkillDefOf.Construction;
            yield return work;
        }
    }
}
