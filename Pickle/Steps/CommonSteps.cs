using System;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorks.Pickle.Runtime;
using Verse;

namespace RescueStatue.Steps
{
    /// <summary>
    /// Shared plumbing for the Rescue Statue steps. Test tooling only, never shipped in the mod's DLL.
    ///
    /// Threading: in an unattended run with a fixture save, Pickle calls steps on a thread-pool thread,
    /// and RimWorld refuses map access there. Every step does ALL of its game access inside
    /// <see cref="OnMain{T}"/>, which posts the work to Pickle's main-thread queue (PickleDriver.Post)
    /// and hands back the result. Nothing touches the game after an await, wherever that resumes.
    /// The steps themselves are added per user story in later phases.
    /// </summary>
    [PickleSteps]
    public class CommonSteps
    {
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

        /// <summary>The current map, or a failed setup if no save is loaded. Main thread only.</summary>
        internal static Map RequireMap(PickleContext ctx)
        {
            Map map = Find.CurrentMap;
            ctx.Require(map != null, "no current map is loaded; load a save first with 'the save ... is loaded'");
            return map;
        }
    }
}
