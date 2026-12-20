using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static RescueStatue.Steps.CommonSteps;

namespace RescueStatue.Steps
{
    /// <summary>
    /// Steps for change request C2 (adjustable auto threshold): setting and reading the value, the
    /// gauge button, and the small window behind it. All game access happens inside OnMain.
    /// </summary>
    [PickleSteps]
    public class ThresholdSteps
    {
        [Given("the statue's auto threshold is set to {int}%")]
        public Task SetThreshold(PickleContext ctx, int percent)
        {
            // Raw: the statue's property does the clamping to the def's limits.
            return OnMain(() => RequireStatue(ctx).AutoThreshold = percent / 100f);
        }

        [Then("the statue's auto threshold is {int}%")]
        public async Task ThresholdIs(PickleContext ctx, int percent)
        {
            string failure = await OnMain(() =>
            {
                float actual = RequireStatue(ctx).AutoThreshold * 100f;
                return Math.Abs(actual - percent) < 0.01f ? null : $"the statue's auto threshold should be {percent}%; it is {actual}%";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue shows the auto rescue gauge button labelled {string}")]
        public async Task ShowsGauge(PickleContext ctx, string label)
        {
            string failure = await OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                Command_AutoThreshold gauge = statue.GetGizmos().OfType<Command_AutoThreshold>().FirstOrDefault();
                if (gauge == null)
                {
                    return $"the statue should show the auto rescue gauge button \"{label}\"; it shows: {DescribeButtons(statue)}";
                }

                return gauge.defaultLabel == label
                    ? null
                    : $"the auto rescue gauge button should read \"{label}\"; it reads \"{gauge.defaultLabel}\" (buttons: {DescribeButtons(statue)})";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue does not show the auto rescue gauge button")]
        public async Task DoesNotShowGauge(PickleContext ctx)
        {
            string failure = await OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                Command_AutoThreshold gauge = statue.GetGizmos().OfType<Command_AutoThreshold>().FirstOrDefault();
                return gauge == null ? null : $"the statue should not show the auto rescue gauge button; it shows: {DescribeButtons(statue)}";
            });
            ctx.Assert(failure == null, failure);
        }

        // ------------------------------------------------------------------------------------
        // The window
        // ------------------------------------------------------------------------------------

        [When("I open the statue's auto rescue window")]
        public Task OpenWindow(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                Command_AutoThreshold gauge = statue.GetGizmos().OfType<Command_AutoThreshold>().FirstOrDefault();
                ctx.Require(gauge != null, $"the statue does not show the auto rescue gauge button; it shows: {DescribeButtons(statue)}");
                gauge.action();
                RequireWindow(ctx);
            });
        }

        [When("I move the auto rescue window's slider to {int}%")]
        public Task MoveSlider(PickleContext ctx, int percent)
        {
            return OnMain(() => RequireWindow(ctx).Percent = percent);
        }

        [When("I press the auto rescue window's {string} button")]
        public Task PressWindowButton(PickleContext ctx, string button)
        {
            return OnMain(() =>
            {
                Dialog_AutoThreshold window = RequireWindow(ctx);
                switch (button)
                {
                    case "OK":
                        window.Confirm();
                        break;
                    case "Cancel":
                        window.Cancel();
                        break;
                    default:
                        ctx.Require(false, $"the auto rescue window has no \"{button}\" button; it has Cancel and OK");
                        break;
                }
            });
        }

        [Then("the auto rescue window's slider runs from {int}% to {int}%")]
        public async Task SliderRuns(PickleContext ctx, int from, int to)
        {
            string failure = await OnMain(() =>
            {
                Dialog_AutoThreshold window = RequireWindow(ctx);
                return window.MinPercent == from && window.MaxPercent == to
                    ? null
                    : $"the slider should run from {from}% to {to}%; it runs from {window.MinPercent}% to {window.MaxPercent}%";
            });
            ctx.Assert(failure == null, failure);
        }

        /// <summary>Main thread. The open auto rescue window.</summary>
        private static Dialog_AutoThreshold RequireWindow(PickleContext ctx)
        {
            Dialog_AutoThreshold window = Find.WindowStack.Windows.OfType<Dialog_AutoThreshold>().FirstOrDefault();
            ctx.Require(window != null, "the auto rescue window is not open; use 'I open the statue's auto rescue window' first");
            return window;
        }

        private static string DescribeButtons(Building_RescueStatue statue)
        {
            List<string> labels = statue.GetGizmos().OfType<Command>().Select(c => c.defaultLabel).ToList();
            return labels.Count == 0 ? "none" : string.Join(", ", labels);
        }
    }
}
