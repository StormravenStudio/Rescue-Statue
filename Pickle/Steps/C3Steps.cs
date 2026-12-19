using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using Verse.AI;
using static RescueStatue.Steps.CommonSteps;

namespace RescueStatue.Steps
{
    /// <summary>
    /// Steps for change request C3 (upgrades take Construction work to install): the work amounts in
    /// the defs, the statue's work state, dev mode and its button, builders and their work settings.
    /// Work numbers in steps are displayed units; the game keeps raw work (60 per displayed unit).
    /// All game access happens inside OnMain.
    /// </summary>
    [PickleSteps]
    public class C3Steps
    {
        private const float RawPerDisplayed = 60f;
        private const float Epsilon = 0.01f;

        private static readonly string[] StageNames = { "built", "silver", "gold", "jade" };

        private const string NoteWork = "c3.upgradeWorkDone";

        /// <summary>Dev mode as it was before a scenario changed it (null: not changed).</summary>
        private static bool? originalDevMode;

        /// <summary>Main thread. Puts Prefs.DevMode back the way it was before a scenario switched it.</summary>
        internal static void RestoreDevMode()
        {
            if (originalDevMode.HasValue)
            {
                Prefs.DevMode = originalDevMode.Value;
                originalDevMode = null;
            }
        }

        // ====================================================================================
        // Helpers (main thread only)
        // ====================================================================================

        private static Building_RescueStatue RequirePending(PickleContext ctx)
        {
            Building_RescueStatue statue = RequireStatue(ctx);
            ctx.Require(statue.PendingStageDef != null, "the statue has no upgrade pending; press the Upgrade button first");
            return statue;
        }

        private static Building_RescueStatue RequireReadyForWork(PickleContext ctx)
        {
            Building_RescueStatue statue = RequirePending(ctx);
            ctx.Require(statue.MaterialsDelivered, "the statue's upgrade does not have all its materials delivered yet; deliver them first");
            return statue;
        }

        private static WorkGiver_DoRescueStatueUpgradeWork RequireWorker(PickleContext ctx)
        {
            WorkGiverDef def = DefDatabase<WorkGiverDef>.AllDefsListForReading.FirstOrDefault(d => d.giverClass == typeof(WorkGiver_DoRescueStatueUpgradeWork));
            ctx.Require(def != null, "no WorkGiverDef has the giver class WorkGiver_DoRescueStatueUpgradeWork");
            WorkGiver_DoRescueStatueUpgradeWork worker = def.Worker as WorkGiver_DoRescueStatueUpgradeWork;
            ctx.Require(worker != null, "the upgrade work giver def does not make a WorkGiver_DoRescueStatueUpgradeWork");
            return worker;
        }

        private static bool IsDoingUpgradeWork(Pawn pawn, Building_RescueStatue statue)
        {
            return pawn.CurJob != null
                && pawn.CurJob.def == RescueStatueDefOf.RescueStatue_DoUpgradeWork
                && pawn.CurJob.targetA.Thing == statue;
        }

        private static SkillRecord ConstructionSkill(PickleContext ctx, Pawn pawn)
        {
            ctx.Require(pawn.skills != null, $"{DescribePawn(pawn)} has no skills");
            return pawn.skills.GetSkill(SkillDefOf.Construction);
        }

        private static string NoteKey(string name) => "c3.constructionXp." + name;

        private static string XpText(SkillRecord skill) => $"{skill.Level}:{skill.xpSinceLastLevel:R}";

        // ====================================================================================
        // Defs
        // ====================================================================================

        [Then("stage {string} of the rescue statue needs {int} raw work to install, shown in the game as {int}")]
        public async Task StageNeedsWork(PickleContext ctx, string stageName, int raw, int shown)
        {
            string failure = await OnMain(() =>
            {
                int index = Array.IndexOf(StageNames, (stageName ?? string.Empty).Trim().ToLowerInvariant());
                ctx.Require(index > 0, $"unknown or base stage \"{stageName}\"; use silver, gold or jade");
                RescueStatueExtension ext = RescueStatueDefOf.RescueStatue.GetModExtension<RescueStatueExtension>();
                ctx.Require(ext != null && index < ext.stages.Count, "the rescue statue's stage table is missing that stage");
                float actual = ext.stages[index].upgradeWork;
                if (Math.Abs(actual - raw) > Epsilon)
                {
                    return $"stage \"{stageName}\" should need {raw} raw work; it needs {actual}";
                }

                return Math.Abs(actual / RawPerDisplayed - shown) <= Epsilon
                    ? null
                    : $"stage \"{stageName}\" should show as {shown} work in the game; it shows {actual / RawPerDisplayed}";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("each upgrade of the rescue statue needs {int} more displayed work than the one before")]
        public async Task EachNeedsMore(PickleContext ctx, int step)
        {
            string failure = await OnMain(() =>
            {
                RescueStatueExtension ext = RescueStatueDefOf.RescueStatue.GetModExtension<RescueStatueExtension>();
                ctx.Require(ext != null && ext.stages.Count > 1, "the rescue statue has no upgrade stages");
                float previous = 0f;
                for (int i = 1; i < ext.stages.Count; i++)
                {
                    float shown = ext.stages[i].upgradeWork / RawPerDisplayed;
                    float expected = i == 1 ? step : previous + step;
                    if (Math.Abs(shown - expected) > Epsilon)
                    {
                        return $"stage {i} should show {expected} work; it shows {shown}";
                    }

                    previous = shown;
                }

                return null;
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the rescue statue's upgrade work giver is for Construction work and needs Manipulation")]
        public async Task WorkGiverIsConstruction(PickleContext ctx)
        {
            string failure = await OnMain(() =>
            {
                WorkGiverDef def = DefDatabase<WorkGiverDef>.AllDefsListForReading.FirstOrDefault(d => d.giverClass == typeof(WorkGiver_DoRescueStatueUpgradeWork));
                ctx.Require(def != null, "no WorkGiverDef has the giver class WorkGiver_DoRescueStatueUpgradeWork");
                if (def.workType != WorkTypeDefOf.Construction)
                {
                    return $"the upgrade work giver should be for Construction; it is for {def.workType?.defName ?? "nothing"}";
                }

                return def.requiredCapacities != null && def.requiredCapacities.Contains(PawnCapacityDefOf.Manipulation)
                    ? null
                    : "the upgrade work giver should need Manipulation";
            });
            ctx.Assert(failure == null, failure);
        }

        // ====================================================================================
        // Statue state
        // ====================================================================================

        [Given("the rest of the upgrade work is done")]
        [When("the rest of the upgrade work is done")]
        public Task RestOfWorkDone(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireReadyForWork(ctx);
                statue.DoUpgradeWork(statue.UpgradeWorkLeft);
            });
        }

        [Given("{int} work is done on the statue's upgrade")]
        [When("{int} work is done on the statue's upgrade")]
        public Task WorkDone(PickleContext ctx, int work)
        {
            return OnMain(() => RequireReadyForWork(ctx).DoUpgradeWork(work * RawPerDisplayed));
        }

        [Then("the statue's upgrade work done is {int} of {int}")]
        public async Task WorkDoneIsOf(PickleContext ctx, int done, int total)
        {
            string failure = await OnMain(() =>
            {
                Building_RescueStatue statue = RequirePending(ctx);
                float actualTotal = statue.PendingStageDef.upgradeWork / RawPerDisplayed;
                float actualDone = actualTotal - statue.UpgradeWorkLeft / RawPerDisplayed;
                return Math.Abs(actualDone - done) <= Epsilon && Math.Abs(actualTotal - total) <= Epsilon
                    ? null
                    : $"the statue's upgrade work done should be {done} of {total}; it is {actualDone} of {actualTotal}";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue has no upgrade work done")]
        public async Task NoWorkDone(PickleContext ctx)
        {
            string failure = await OnMain(() =>
            {
                float done = RequireStatue(ctx).UpgradeWorkDone;
                return Math.Abs(done) <= Epsilon ? null : $"the statue should have no upgrade work done; it has {done} raw";
            });
            ctx.Assert(failure == null, failure);
        }

        [When("I note the statue's upgrade work done")]
        [Given("I note the statue's upgrade work done")]
        public Task NoteWorkDone(PickleContext ctx)
        {
            return OnMain(() => TestState.Of(ctx).Conditions[NoteWork] = RequireStatue(ctx).UpgradeWorkDone.ToString("R"));
        }

        [Then("the statue's upgrade work done is unchanged")]
        public async Task WorkDoneUnchanged(PickleContext ctx)
        {
            string failure = await OnMain(() =>
            {
                TestState state = TestState.Of(ctx);
                ctx.Require(state.Conditions.TryGetValue(NoteWork, out string noted), "no upgrade work was noted; add 'I note the statue's upgrade work done' first");
                float before = float.Parse(noted, System.Globalization.CultureInfo.InvariantCulture);
                float now = RequireStatue(ctx).UpgradeWorkDone;
                return Math.Abs(now - before) <= Epsilon ? null : $"the statue's upgrade work done should be unchanged at {before} raw; it is {now}";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue's upgrade work done is at least {int} work")]
        public async Task WorkDoneAtLeast(PickleContext ctx, int work)
        {
            string failure = await OnMain(() =>
            {
                float done = RequireStatue(ctx).UpgradeWorkDone;
                return done >= work * RawPerDisplayed - Epsilon ? null : $"the statue's upgrade work done should be at least {work}; it is {done / RawPerDisplayed}";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue has all the materials for its upgrade delivered")]
        public async Task MaterialsAreDelivered(PickleContext ctx)
        {
            string failure = await OnMain(() => RequirePending(ctx).MaterialsDelivered ? null : "the statue should have all the materials for its upgrade delivered; it does not");
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue does not have all the materials for its upgrade delivered")]
        public async Task MaterialsAreNotDelivered(PickleContext ctx)
        {
            string failure = await OnMain(() => RequirePending(ctx).MaterialsDelivered ? "the statue should not have all the materials for its upgrade delivered; it does" : null);
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue holds {int} {string}")]
        public async Task HoldsCount(PickleContext ctx, int count, string material)
        {
            string failure = await OnMain(() =>
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(material);
                ctx.Require(def != null, $"there is no thing def called \"{material}\"");
                int actual = RequireStatue(ctx).GetDirectlyHeldThings().TotalStackCountOfDef(def);
                return actual == count ? null : $"the statue should hold {count} {material}; it holds {actual}";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue holds no delivered materials")]
        public async Task HoldsNothing(PickleContext ctx)
        {
            string failure = await OnMain(() =>
            {
                int count = RequireStatue(ctx).GetDirectlyHeldThings().Count;
                return count == 0 ? null : $"the statue should hold no delivered materials; it holds {count} stack(s)";
            });
            ctx.Assert(failure == null, failure);
        }

        // ====================================================================================
        // Dev mode and its button
        // ====================================================================================

        [Given("dev mode is switched on")]
        public Task DevOn(PickleContext ctx) => OnMain(() => SetDevMode(true));

        [Given("dev mode is switched off")]
        public Task DevOff(PickleContext ctx) => OnMain(() => SetDevMode(false));

        private static void SetDevMode(bool on)
        {
            if (!originalDevMode.HasValue)
            {
                originalDevMode = Prefs.DevMode;
            }

            Prefs.DevMode = on;
        }

        private static Command FindDevButton(Building_RescueStatue statue, string text)
        {
            return statue.GetGizmos().OfType<Command>().FirstOrDefault(c => c.defaultLabel != null && c.defaultLabel.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        [Then("the statue shows the dev button {string}")]
        public async Task ShowsDevButton(PickleContext ctx, string text)
        {
            string failure = await OnMain(() => FindDevButton(RequireStatue(ctx), text) != null ? null : $"the statue should show the dev button \"{text}\"; it does not");
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue does not show the dev button {string}")]
        public async Task DoesNotShowDevButton(PickleContext ctx, string text)
        {
            string failure = await OnMain(() => FindDevButton(RequireStatue(ctx), text) == null ? null : $"the statue should not show the dev button \"{text}\"; it does");
            ctx.Assert(failure == null, failure);
        }

        [When("I press the statue's dev button {string}")]
        public Task PressDevButton(PickleContext ctx, string text)
        {
            return OnMain(() =>
            {
                Command button = FindDevButton(RequireStatue(ctx), text);
                ctx.Require(button != null, $"the statue does not show the dev button \"{text}\"");
                var action = button as Command_Action;
                ctx.Require(action != null, $"the dev button \"{text}\" is a {button.GetType().Name}, not an action button");
                action.action();
            });
        }

        // ====================================================================================
        // Colonists
        // ====================================================================================

        [Given("{string} is set to do only the work {string}")]
        public Task SetOnlyWork(PickleContext ctx, string name, string works)
        {
            return OnMain(() =>
            {
                Pawn pawn = RequirePawn(ctx, name).Pawn;
                ctx.Require(pawn.workSettings != null, $"{DescribePawn(pawn)} has no work settings");
                pawn.workSettings.EnableAndInitialize();

                var wanted = new HashSet<WorkTypeDef>();
                foreach (string part in works.Split(','))
                {
                    string workName = part.Trim();
                    if (workName.Length == 0)
                    {
                        continue;
                    }

                    WorkTypeDef def = DefDatabase<WorkTypeDef>.GetNamedSilentFail(workName);
                    ctx.Require(def != null, $"there is no work type called \"{workName}\"");
                    ctx.Require(!pawn.WorkTypeIsDisabled(def), $"{DescribePawn(pawn)} can never do {workName}");
                    wanted.Add(def);
                }

                foreach (WorkTypeDef def in DefDatabase<WorkTypeDef>.AllDefsListForReading)
                {
                    if (pawn.WorkTypeIsDisabled(def))
                    {
                        continue;
                    }

                    pawn.workSettings.SetPriority(def, wanted.Contains(def) ? 1 : 0);
                }
            });
        }

        [Given("the Construction skill of {string} is set to {int}")]
        public Task SetConstructionSkill(PickleContext ctx, string name, int level)
        {
            return OnMain(() =>
            {
                Pawn pawn = RequirePawn(ctx, name).Pawn;
                SkillRecord skill = ConstructionSkill(ctx, pawn);
                ctx.Require(!skill.TotallyDisabled, $"{DescribePawn(pawn)} can't do Construction");
                skill.Level = level;
                skill.xpSinceLastLevel = 0f;
                skill.passion = Passion.None;
                ctx.Require(skill.Level == level, $"{DescribePawn(pawn)} did not get Construction {level}");
            });
        }

        [Given("I note the Construction experience of {string}")]
        [When("I note the Construction experience of {string}")]
        public Task NoteConstructionXp(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = RequirePawn(ctx, name).Pawn;
                SkillRecord skill = ConstructionSkill(ctx, pawn);
                TestState.Of(ctx).Conditions[NoteKey(name)] = $"{skill.Level}|{skill.xpSinceLastLevel.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}";
            });
        }

        [Then("the Construction experience of {string} has grown")]
        public async Task ConstructionXpGrown(PickleContext ctx, string name)
        {
            string failure = await OnMain(() =>
            {
                Pawn pawn = RequirePawn(ctx, name).Pawn;
                SkillRecord skill = ConstructionSkill(ctx, pawn);
                ctx.Require(TestState.Of(ctx).Conditions.TryGetValue(NoteKey(name), out string noted), $"no Construction experience was noted for \"{name}\"");
                string[] parts = noted.Split('|');
                int level = int.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
                float xp = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
                bool grown = skill.Level > level || (skill.Level == level && skill.xpSinceLastLevel > xp);
                return grown ? null : $"the Construction experience of \"{name}\" should have grown from level {level}, {xp} xp; it is level {skill.Level}, {skill.xpSinceLastLevel} xp";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("{string} is working on the statue's upgrade")]
        public async Task IsWorking(PickleContext ctx, string name)
        {
            string failure = await OnMain(() =>
            {
                Pawn pawn = RequirePawn(ctx, name).Pawn;
                return IsDoingUpgradeWork(pawn, RequireStatue(ctx)) ? null : $"\"{name}\" should be working on the statue's upgrade; their job is {pawn.CurJob?.def.defName ?? "none"}";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("{string} is not working on the statue's upgrade")]
        public async Task IsNotWorking(PickleContext ctx, string name)
        {
            string failure = await OnMain(() =>
            {
                Pawn pawn = RequirePawn(ctx, name).Pawn;
                return IsDoingUpgradeWork(pawn, RequireStatue(ctx)) ? $"\"{name}\" should not be working on the statue's upgrade, but is" : null;
            });
            ctx.Assert(failure == null, failure);
        }

        [When("I let the game run until {string} is working on the statue's upgrade, at most {int} ticks", TimeoutSeconds = 300)]
        public async Task RunUntilWorking(PickleContext ctx, string name, int maxTicks)
        {
            await OnMain(() =>
            {
                RequireStatue(ctx);
                RequirePawn(ctx, name);
                ctx.Require(maxTicks > 0, "the tick limit must be above 0");
            });

            int ticksRun = 0;
            bool reached = false;
            while (true)
            {
                int ran = ticksRun;
                bool done = await OnMain(() =>
                {
                    Building_RescueStatue statue = RequireStatue(ctx);
                    Pawn pawn = RequirePawn(ctx, name).Pawn;
                    int chunk = 0;
                    while (!IsDoingUpgradeWork(pawn, statue) && ran + chunk < maxTicks && chunk < 60)
                    {
                        Find.TickManager.DoSingleTick();
                        chunk++;
                    }

                    ticksRun = ran + chunk;
                    reached = IsDoingUpgradeWork(pawn, statue);
                    return reached || ticksRun >= maxTicks;
                });

                if (done)
                {
                    break;
                }

                await ctx.WaitFrames(1);
            }

            ctx.Attach("work-wait", $"ran {ticksRun} ticks; reached: {reached}");
            ctx.Assert(reached, $"\"{name}\" did not start working on the statue's upgrade within {maxTicks} ticks");
        }

        [Then("the upgrade work giver has a job for {string} at the statue")]
        public async Task GiverHasJob(PickleContext ctx, string name)
        {
            string failure = await OnMain(() => AskGiver(ctx, name) ? null : $"the upgrade work giver should have a job for \"{name}\" at the statue; it has none");
            ctx.Assert(failure == null, failure);
        }

        [Then("the upgrade work giver has no job for {string} at the statue")]
        public async Task GiverHasNoJob(PickleContext ctx, string name)
        {
            string failure = await OnMain(() => AskGiver(ctx, name) ? $"the upgrade work giver should have no job for \"{name}\" at the statue; it has one" : null);
            ctx.Assert(failure == null, failure);
        }

        private static bool AskGiver(PickleContext ctx, string name)
        {
            Building_RescueStatue statue = RequireStatue(ctx);
            Pawn pawn = RequirePawn(ctx, name).Pawn;
            WorkGiver_DoRescueStatueUpgradeWork worker = RequireWorker(ctx);
            if (!worker.HasJobOnThing(pawn, statue, false))
            {
                return false;
            }

            Job job = worker.JobOnThing(pawn, statue, false);
            return job != null && job.def == RescueStatueDefOf.RescueStatue_DoUpgradeWork;
        }

        [When("the current job of {string} is interrupted")]
        public Task InterruptJob(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Pawn pawn = RequirePawn(ctx, name).Pawn;
                ctx.Require(pawn.jobs != null, $"{DescribePawn(pawn)} has no job tracker");
                pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
            });
        }
    }
}
