using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorks.Pickle.Runtime;
using RimWorld;
using Verse;

namespace RescueStatue.Steps
{
    /// <summary>
    /// Shared plumbing and the steps every story uses. Test tooling only, never shipped in the
    /// mod's DLL.
    ///
    /// Threading: once a game is running, Pickle calls steps on a thread-pool thread, and RimWorld
    /// refuses map access there. Every step does ALL of its game access inside <see cref="OnMain{T}"/>,
    /// which posts the work to Pickle's main-thread queue (PickleDriver.Post) and hands back the
    /// result. Nothing touches the game after an await, wherever that resumes. Waiting is done by
    /// polling with OnMain between awaits, never by blocking the main thread.
    /// </summary>
    [PickleSteps]
    public class CommonSteps
    {
        internal const string LogPrefix = "[RescueStatue tests] ";

        /// <summary>Ticks run per main-thread callback when the game runs for real, so the game
        /// keeps drawing frames during a long run.</summary>
        private const int TicksPerChunk = 60;

        // ====================================================================================
        // Main-thread plumbing
        // ====================================================================================

        /// <summary>Runs <paramref name="work"/> on the game's main thread and returns its result. An
        /// exception it throws (including a failed ctx.Assert/Require) faults the returned task.</summary>
        internal static Task<T> OnMain<T>(Func<T> work)
        {
            var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            PickleDriver.Post(() =>
            {
                try
                {
                    tcs.SetResult(work());
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            });
            return tcs.Task;
        }

        internal static Task OnMain(Action work) => OnMain(() => { work(); return true; });

        /// <summary>
        /// Polls <paramref name="condition"/> on the main thread every few frames until it returns
        /// true. Returns false when <paramref name="timeoutSeconds"/> of real time pass first. An
        /// exception thrown by the condition ends the wait.
        /// </summary>
        internal static async Task<bool> PollUntil(PickleContext ctx, Func<bool> condition, double timeoutSeconds, int framesBetween = 5)
        {
            Stopwatch clock = Stopwatch.StartNew();
            while (true)
            {
                if (await OnMain(condition))
                {
                    return true;
                }

                if (clock.Elapsed.TotalSeconds > timeoutSeconds)
                {
                    return false;
                }

                await ctx.WaitFrames(framesBetween);
            }
        }

        /// <summary>
        /// Runs the whole game for <paramref name="ticks"/> real ticks with DoSingleTick, so it works
        /// while the game is paused. Ticks in chunks inside main-thread callbacks and lets a frame
        /// draw between chunks.
        /// </summary>
        internal static async Task RunGameTicks(PickleContext ctx, int ticks)
        {
            int target = await OnMain(() =>
            {
                RequireMap(ctx);
                return Find.TickManager.TicksGame + ticks;
            });

            while (true)
            {
                bool finished = await OnMain(() =>
                {
                    for (int i = 0; i < TicksPerChunk && Find.TickManager.TicksGame < target; i++)
                    {
                        Find.TickManager.DoSingleTick();
                    }

                    return Find.TickManager.TicksGame >= target;
                });

                if (finished)
                {
                    return;
                }

                await ctx.WaitFrames(1);
            }
        }

        // ====================================================================================
        // Lookups (main thread only)
        // ====================================================================================

        /// <summary>The current map, or a failed setup if no game is running.</summary>
        internal static Map RequireMap(PickleContext ctx)
        {
            Map map = Current.ProgramState == ProgramState.Playing ? Find.CurrentMap : null;
            ctx.Require(map != null, "no current map; generate a map first with 'a fresh test map of 200 by 200 cells is generated'");
            return map;
        }

        internal static IntVec3 RequireCell(PickleContext ctx, Map map, int x, int z)
        {
            var cell = new IntVec3(x, 0, z);
            ctx.Require(cell.InBounds(map), $"cell ({x}, {z}) is outside the map, which is {map.Size.x} by {map.Size.z}");
            return cell;
        }

        /// <summary>The scenario's statue, spawned on the current map.</summary>
        internal static Building_RescueStatue RequireStatue(PickleContext ctx)
        {
            RequireMap(ctx);
            TestState state = TestState.Of(ctx);
            ctx.Require(state.Statue != null, "there is no statue in this scenario; add 'a finished rescue statue stands at (100, 100)' first");
            ctx.Require(state.Statue.Spawned, $"the statue is not standing on the map (destroyed: {state.Statue.Destroyed})");
            return state.Statue;
        }

        /// <summary>A pawn this scenario made, under its test name. It may be dead or carried.</summary>
        internal static TestPawn RequirePawn(PickleContext ctx, string name)
        {
            TestState state = TestState.Of(ctx);
            if (!state.Pawns.TryGetValue(name, out TestPawn pawn))
            {
                string known = state.Pawns.Count == 0 ? "none" : string.Join(", ", state.Pawns.Keys);
                ctx.Require(false, $"no pawn called \"{name}\" was made in this scenario; known: {known}");
            }

            return pawn;
        }

        /// <summary>The cell N cells east of the statue's footprint: (101 + N, 100) for a statue at (100, 100).</summary>
        internal static IntVec3 CellEastOfStatue(PickleContext ctx, Building_RescueStatue statue, int cells)
        {
            CellRect rect = statue.OccupiedRect();
            var cell = new IntVec3(rect.maxX + cells, 0, rect.minZ);
            ctx.Require(cell.InBounds(statue.Map), $"{cells} cells east of the statue is {cell}, outside the map");
            return cell;
        }

        /// <summary>The 12 cells touching the statue's 2 by 2 footprint.</summary>
        internal static List<IntVec3> CellsTouching(Building_RescueStatue statue) => GenAdj.CellsAdjacent8Way(statue).ToList();

        internal static string DescribeCell(IntVec3 c) => $"({c.x}, {c.z})";

        internal static string DescribePawn(Pawn p)
        {
            if (p == null)
            {
                return "nobody";
            }

            string where = p.Spawned ? DescribeCell(p.Position) : p.Dead ? "dead" : $"not on the map (held by {p.ParentHolder?.GetType().Name ?? "nothing"})";
            string health = p.health == null ? "?" : $"{p.health.summaryHealth.SummaryHealthPercent:P1}";
            return $"{p.LabelShort} [id {p.ThingID}, at {where}, health {health}, downed {(!p.Dead && p.Downed)}]";
        }

        // ====================================================================================
        // Common steps
        // ====================================================================================

        [Given("the colony's standing colonists are drafted")]
        public Task DraftStandingColonists(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                int drafted = 0;
                foreach (Pawn p in map.mapPawns.FreeColonistsSpawned.ToList())
                {
                    if (p.Downed || p.Dead)
                    {
                        continue;
                    }

                    ctx.Require(p.drafter != null, $"{DescribePawn(p)} can't be drafted");
                    p.jobs?.StopAll();
                    p.drafter.Drafted = true;
                    drafted++;
                }

                Log.Message($"{LogPrefix}drafted {drafted} standing colonist(s)");
            });
        }

        [When("the game runs for {int} ticks", TimeoutSeconds = 300)]
        public Task GameRuns(PickleContext ctx, int ticks)
        {
            ctx.Require(ticks > 0, "the number of ticks must be above 0");
            return RunGameTicks(ctx, ticks);
        }

        [Given("Ideology is active")]
        public Task IdeologyIsActive(PickleContext ctx)
        {
            return OnMain(() => ctx.Require(ModsConfig.IdeologyActive, "this scenario needs Ideology active, and it isn't"));
        }

        [Given("Ideology is not active")]
        public Task IdeologyIsNotActive(PickleContext ctx)
        {
            return OnMain(() => ctx.Require(!ModsConfig.IdeologyActive, "this scenario needs Ideology inactive, and it is active"));
        }
    }
}
