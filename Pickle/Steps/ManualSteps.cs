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
    /// Steps for User Story 2 (manual mode and the Rescue button): switching mode, finding the
    /// statue's buttons, using and checking them, and the statue's inspect text. All game access
    /// happens inside OnMain.
    /// </summary>
    [PickleSteps]
    public class ManualSteps
    {
        // ====================================================================================
        // Mode
        // ====================================================================================

        [Given("the statue is switched to {word} mode")]
        public Task StatueSwitchedToMode(PickleContext ctx, string mode)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                statue.Mode = ParseMode(ctx, mode);
            });
        }

        [Then("the statue is in {word} mode")]
        public async Task StatueIsInMode(PickleContext ctx, string mode)
        {
            string failure = await OnMain(() =>
            {
                RescueMode expected = ParseMode(ctx, mode);
                Building_RescueStatue statue = RequireStatue(ctx);
                return statue.Mode == expected ? null : $"expected the statue in {expected} mode, it is in {statue.Mode} mode";
            });
            ctx.Assert(failure == null, failure);
        }

        private static RescueMode ParseMode(PickleContext ctx, string text)
        {
            switch ((text ?? string.Empty).ToLowerInvariant())
            {
                case "auto":
                    return RescueMode.Auto;
                case "manual":
                    return RescueMode.Manual;
                default:
                    ctx.Require(false, $"unknown mode \"{text}\"; use auto or manual");
                    return RescueMode.Auto;
            }
        }

        // ====================================================================================
        // Inspect text
        // ====================================================================================

        [Then("the statue's info shows {string}")]
        public async Task InfoShows(PickleContext ctx, string text)
        {
            string failure = await OnMain(() =>
            {
                string info = RequireStatue(ctx).GetInspectString();
                return info.Contains(text) ? null : $"the statue's info should show \"{text}\"; it says: {info.Replace("\n", " | ")}";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue's info does not show {string}")]
        public async Task InfoDoesNotShow(PickleContext ctx, string text)
        {
            string failure = await OnMain(() =>
            {
                string info = RequireStatue(ctx).GetInspectString();
                return !info.Contains(text) ? null : $"the statue's info should not show \"{text}\"; it says: {info.Replace("\n", " | ")}";
            });
            ctx.Assert(failure == null, failure);
        }

        // ====================================================================================
        // Buttons
        // ====================================================================================

        [Then("the statue shows the {string} button")]
        public async Task ShowsButton(PickleContext ctx, string button)
        {
            string failure = await OnMain(() =>
            {
                Gizmo g = FindButton(ctx, RequireStatue(ctx), button);
                return g != null ? null : $"the statue should show the \"{button}\" button; it shows: {DescribeButtons(RequireStatue(ctx))}";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue does not show the {string} button")]
        public async Task DoesNotShowButton(PickleContext ctx, string button)
        {
            string failure = await OnMain(() =>
            {
                Gizmo g = FindButton(ctx, RequireStatue(ctx), button);
                return g == null ? null : $"the statue should not show the \"{button}\" button; it shows: {DescribeButtons(RequireStatue(ctx))}";
            });
            ctx.Assert(failure == null, failure);
        }

        [When("I press the statue's {string} button")]
        public Task PressButton(PickleContext ctx, string button)
        {
            return OnMain(() =>
            {
                Gizmo g = RequireButton(ctx, RequireStatue(ctx), button);
                if (g is Command_Toggle toggle)
                {
                    toggle.toggleAction();
                }
                else if (g is Command_Action action)
                {
                    action.action();
                }
                else
                {
                    ctx.Require(false, $"the \"{button}\" button is a {g.GetType().Name}, which \"press\" can't use; use \"I use the statue's Rescue button on ...\"");
                }
            });
        }

        [When("I use the statue's Rescue button on {string}", TimeoutSeconds = 30)]
        public Task UseRescueButton(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                Pawn pawn = RequirePawn(ctx, name).Pawn;
                var button = RequireButton(ctx, statue, "Rescue") as Command_Target;
                ctx.Require(button != null, "the Rescue button is not a targeting button");
                ctx.Require(!button.Disabled, $"the Rescue button is disabled: {button.disabledReason}");
                ctx.Require(button.targetingParams.CanTarget(new TargetInfo(pawn)), $"the Rescue button does not accept \"{name}\" as a target: {DescribePawn(pawn)}");
                button.action(pawn);
            });
        }

        [Then("the statue's Rescue button can't target {string}")]
        public async Task RescueButtonCantTarget(PickleContext ctx, string name)
        {
            string failure = await OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                Pawn pawn = RequirePawn(ctx, name).Pawn;
                var button = RequireButton(ctx, statue, "Rescue") as Command_Target;
                ctx.Require(button != null, "the Rescue button is not a targeting button");
                bool accepted = pawn.Spawned && button.targetingParams.CanTarget(new TargetInfo(pawn));
                return accepted ? $"the Rescue button should refuse \"{name}\" but accepts them: {DescribePawn(pawn)}" : null;
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue's Rescue button can't target the corpse of {string}")]
        public async Task RescueButtonCantTargetCorpse(PickleContext ctx, string name)
        {
            string failure = await OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                Pawn pawn = RequirePawn(ctx, name).Pawn;
                ctx.Require(pawn.Dead && pawn.Corpse != null && pawn.Corpse.Spawned, $"\"{name}\" has no corpse on the map: {DescribePawn(pawn)}");
                var button = RequireButton(ctx, statue, "Rescue") as Command_Target;
                ctx.Require(button != null, "the Rescue button is not a targeting button");
                return button.targetingParams.CanTarget(new TargetInfo(pawn.Corpse))
                    ? $"the Rescue button should refuse the corpse of \"{name}\" but accepts it"
                    : null;
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("the statue's Rescue button is disabled, saying how long until the next charge")]
        public async Task RescueButtonDisabled(PickleContext ctx)
        {
            string failure = await OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                Gizmo g = RequireButton(ctx, statue, "Rescue");
                var command = g as Command;
                ctx.Require(command != null, "the Rescue button is not a command");
                if (!command.Disabled)
                {
                    return "the Rescue button should be disabled but it is enabled";
                }

                string time = statue.TicksToNextCharge.ToStringTicksToPeriod();
                string reason = command.disabledReason ?? string.Empty;
                return reason.Contains(time)
                    ? null
                    : $"the Rescue button's reason should contain the time to the next charge \"{time}\"; it says \"{reason}\"";
            });
            ctx.Assert(failure == null, failure);
        }

        [Then("trying the statue's rescue on {string} fails")]
        public async Task TryingRescueFails(PickleContext ctx, string name)
        {
            string failure = await OnMain(() =>
            {
                Building_RescueStatue statue = RequireStatue(ctx);
                Pawn pawn = RequirePawn(ctx, name).Pawn;
                return statue.TryRescueManual(pawn) ? $"the statue's rescue of \"{name}\" should have failed but moved them: {DescribePawn(pawn)}" : null;
            });
            ctx.Assert(failure == null, failure);
        }

        // ====================================================================================
        // Finding buttons by their text key
        // ====================================================================================

        private static string KeyFor(PickleContext ctx, string button)
        {
            switch ((button ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "mode": return "RescueStatue_Command_Mode";
                case "rescue": return "RescueStatue_Command_Rescue";
                case "rescue slaves": return "RescueStatue_Command_ToggleSlaves";
                case "rescue animals": return "RescueStatue_Command_ToggleAnimals";
                case "upgrade": return "RescueStatue_Command_Upgrade";
                case "cancel upgrade": return "RescueStatue_Command_CancelUpgrade";
                default:
                    ctx.Require(false, $"unknown button \"{button}\"; use Mode, Rescue, Rescue slaves, Rescue animals, Upgrade or Cancel upgrade");
                    return null;
            }
        }

        /// <summary>True when the label is the key's text, with any {0}, {1} filled by anything.</summary>
        private static bool LabelMatchesKey(string label, string key)
        {
            const string Marker = "\u0001";
            string template = key.Translate(Marker, Marker).Resolve();
            if (!template.Contains(Marker))
            {
                return label == template;
            }

            string[] parts = template.Split(new[] { Marker }, StringSplitOptions.None);
            if (!label.StartsWith(parts[0], StringComparison.Ordinal) || !label.EndsWith(parts[parts.Length - 1], StringComparison.Ordinal))
            {
                return false;
            }

            return label.Length >= parts[0].Length + parts[parts.Length - 1].Length;
        }

        internal static Gizmo FindButton(PickleContext ctx, Building_RescueStatue statue, string button)
        {
            string key = KeyFor(ctx, button);
            return statue.GetGizmos().FirstOrDefault(g => g is Command c && c.defaultLabel != null && LabelMatchesKey(c.defaultLabel, key));
        }

        private static Gizmo RequireButton(PickleContext ctx, Building_RescueStatue statue, string button)
        {
            Gizmo g = FindButton(ctx, statue, button);
            ctx.Require(g != null, $"the statue does not show the \"{button}\" button; it shows: {DescribeButtons(statue)}");
            return g;
        }

        private static string DescribeButtons(Building_RescueStatue statue)
        {
            List<string> labels = statue.GetGizmos().OfType<Command>().Select(c => c.defaultLabel).ToList();
            return labels.Count == 0 ? "none" : string.Join(", ", labels);
        }
    }
}
