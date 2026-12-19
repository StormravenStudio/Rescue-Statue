using System.Threading.Tasks;
using RimWorks.Pickle;
using static RescueStatue.Steps.CommonSteps;

namespace RescueStatue.Steps
{
    /// <summary>
    /// Steps for User Story 3 (who can be rescued, and the toggles). Spawning and downing the
    /// different kinds of pawn, beds, carrying, the toggle and button checks live in RescueSteps,
    /// BuildSteps and ManualSteps; this file adds the steps that set the toggles directly.
    /// All game access happens inside OnMain.
    /// </summary>
    [PickleSteps]
    public class EligibilitySteps
    {
        [Given("the statue's slave toggle is turned off")]
        public Task SlaveToggleTurnedOff(PickleContext ctx) => SetToggle(ctx, true, false);

        [Given("the statue's slave toggle is turned on")]
        public Task SlaveToggleTurnedOn(PickleContext ctx) => SetToggle(ctx, true, true);

        [Given("the statue's animal toggle is turned off")]
        public Task AnimalToggleTurnedOff(PickleContext ctx) => SetToggle(ctx, false, false);

        [Given("the statue's animal toggle is turned on")]
        public Task AnimalToggleTurnedOn(PickleContext ctx) => SetToggle(ctx, false, true);

        private static Task SetToggle(PickleContext ctx, bool slaves, bool on)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                if (slaves)
                {
                    statue.RescueSlaves = on;
                }
                else
                {
                    statue.RescueAnimals = on;
                }
            });
        }
    }
}
