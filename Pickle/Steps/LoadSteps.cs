using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using UnityEngine;
using Verse;
using static RescueStatue.Steps.CommonSteps;

namespace RescueStatue.Steps
{
    /// <summary>
    /// Takes a copy of the warnings in the game's log the first time Pickle builds its step table,
    /// which happens when a run starts at the main menu, before any scenario. That is the "while the
    /// game started" window, the same one Pickle's own "no errors were logged while the game
    /// started" uses for errors.
    /// </summary>
    [PickleEntry]
    public static class StartupLogSnapshot
    {
        private static List<string> startupWarnings;
        private static int messagesInLog;

        /// <summary>The warnings logged while the game started, or null if no copy was taken yet.</summary>
        internal static List<string> StartupWarnings => startupWarnings;

        /// <summary>How many log entries were held when the copy was taken. The game's log keeps
        /// only its newest entries, so a full log may have dropped older warnings.</summary>
        internal static int MessagesInLog => messagesInLog;

        /// <summary>Called by Pickle once, before it scans for step classes.</summary>
        public static void Init()
        {
            if (startupWarnings == null)
            {
                Take();
            }
        }

        internal static void Take()
        {
            List<LogMessage> all = Log.Messages.ToList();
            messagesInLog = all.Count;
            startupWarnings = all.Where(m => m.type == LogMessageType.Warning).Select(m => m.text).ToList();
        }
    }

    /// <summary>Load checks for loads-cleanly.feature that Pickle doesn't ship. They run at the main
    /// menu and need no game.</summary>
    [PickleSteps]
    public class LoadSteps
    {
        [Then("the texture {string} exists")]
        public async Task TextureExists(PickleContext ctx, string path)
        {
            bool found = await OnMain(() => ContentFinder<Texture2D>.Get(path, false) != null);
            ctx.Assert(found, $"no texture at \"{path}\" (looked for Textures/{path}.png in the loaded mods)");
        }

        [Then("the text key {string} exists")]
        public async Task TextKeyExists(PickleContext ctx, string key)
        {
            bool found = await OnMain(() =>
                (LanguageDatabase.activeLanguage?.HaveTextForKey(key) ?? false)
                || (LanguageDatabase.defaultLanguage?.HaveTextForKey(key) ?? false));
            ctx.Assert(found, $"no translation for the key \"{key}\" in the active or the default language");
        }

        [Then("no warnings were logged while the game started")]
        public async Task NoStartupWarnings(PickleContext ctx)
        {
            string failure = await OnMain(() =>
            {
                string note = string.Empty;
                if (StartupLogSnapshot.StartupWarnings == null)
                {
                    // Pickle did not call Init: take the copy now and say so.
                    StartupLogSnapshot.Take();
                    note = " (copy of the log taken at this step, not before the first scenario)";
                }

                List<string> warnings = StartupLogSnapshot.StartupWarnings;
                ctx.Attach("startup-log", $"{StartupLogSnapshot.MessagesInLog} log entries held when copied{note}; {warnings.Count} warning(s)");
                return warnings.Count == 0
                    ? null
                    : $"{warnings.Count} warning(s) were logged while the game started{note}:\n" + string.Join("\n", warnings.Select(w => "  " + w));
            });
            ctx.Assert(failure == null, failure);
        }
    }
}
