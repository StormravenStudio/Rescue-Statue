using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using UnityEngine;
using Verse;
using static RescueStatue.Steps.CommonSteps;

namespace RescueStatue.Steps
{
    /// <summary>
    /// Takes a copy of the errors and warnings in the game's log (kind, text and stack trace) the
    /// first time Pickle builds its step table, which happens when a run starts at the main menu,
    /// before any scenario. That is the "while the game started" window, the same one Pickle's own
    /// "no errors were logged while the game started" uses for errors.
    /// </summary>
    [PickleEntry]
    public static class StartupLogSnapshot
    {
        private static List<LogLine> startupLines;
        private static int messagesInLog;
        private static int logCapacity = -1;
        private static bool loggingStopped;

        /// <summary>The errors and warnings logged while the game started, or null if no copy was taken yet.</summary>
        internal static List<LogLine> StartupLines => startupLines;

        /// <summary>How many log entries were held when the copy was taken.</summary>
        internal static int MessagesInLog => messagesInLog;

        /// <summary>How many entries the game's log keeps (it drops the oldest past that), or -1 if
        /// that couldn't be read.</summary>
        internal static int LogCapacity => logCapacity;

        /// <summary>True when the game had stopped logging altogether (too many messages).</summary>
        internal static bool LoggingStopped => loggingStopped;

        /// <summary>Called by Pickle once, before it scans for step classes.</summary>
        public static void Init()
        {
            if (startupLines == null)
            {
                Take();
            }
        }

        internal static void Take()
        {
            List<LogMessage> all = Log.Messages.ToList();
            messagesInLog = all.Count;
            logCapacity = ReadLogCapacity();
            loggingStopped = ReadLoggingStopped();
            startupLines = all
                .Where(m => m.type == LogMessageType.Warning || m.type == LogMessageType.Error)
                .Select(m => new LogLine(
                    m.type == LogMessageType.Error ? LogLineKind.Error : LogLineKind.Warning,
                    m.text,
                    m.StackTrace,
                    "startup log"))
                .ToList();
        }

        /// <summary>The log's queue size (Log.messageQueue.maxMessages), read by reflection; -1 if not found.</summary>
        private static int ReadLogCapacity()
        {
            object queue = AccessTools.Field(typeof(Log), "messageQueue")?.GetValue(null);
            if (queue == null)
            {
                return -1;
            }

            object max = AccessTools.Field(queue.GetType(), "maxMessages")?.GetValue(queue);
            return max is int n ? n : -1;
        }

        /// <summary>Log.reachedMaxMessagesLimit, read by reflection; false if not found.</summary>
        private static bool ReadLoggingStopped()
        {
            object value = AccessTools.Field(typeof(Log), "reachedMaxMessagesLimit")?.GetValue(null);
            return value is bool b && b;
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

        /// <summary>The startup copy of the log, through <see cref="LogRule"/>: errors and warnings
        /// involving Rescue Statue fail; other warnings are listed in the report.</summary>
        [Then("no warnings involving Rescue Statue were logged while the game started")]
        public async Task NoOwnStartupWarnings(PickleContext ctx)
        {
            string failure = await OnMain(() =>
            {
                string note = string.Empty;
                if (StartupLogSnapshot.StartupLines == null)
                {
                    // Pickle did not call Init: take the copy now and say so.
                    StartupLogSnapshot.Take();
                    note = " (copy of the log taken at this step, not before the first scenario)";
                }

                List<LogLine> lines = StartupLogSnapshot.StartupLines;
                int held = StartupLogSnapshot.MessagesInLog;
                int capacity = StartupLogSnapshot.LogCapacity;
                string capacityText = capacity >= 0 ? $"the log keeps at most {capacity}" : "the log's size limit could not be read";
                ctx.Attach("startup-log", $"{held} log entries held when copied{note}; {capacityText}; "
                    + $"{lines.Count(l => l.Kind == LogLineKind.Warning)} warning(s), {lines.Count(l => l.Kind == LogLineKind.Error)} error(s)");

                if ((capacity >= 0 && held >= capacity) || StartupLogSnapshot.LoggingStopped)
                {
                    string why = StartupLogSnapshot.LoggingStopped
                        ? "the game had stopped logging (too many messages)"
                        : $"the game's log was full ({held} of {capacity} entries) when it was copied";
                    ctx.Attach("startup-log-warning", $"WARNING: {why}, so older entries may be missing: a warning or error involving Rescue Statue could have been pushed out before this check saw it.");
                }

                List<string> failing = LogRule.Check(ctx, "startup", lines);
                return failing.Count == 0
                    ? null
                    : $"{failing.Count} error(s) or warning(s) involving Rescue Statue were logged while the game started{note}:\n" + string.Join("\n", failing.Select(f => "  " + f));
            });
            ctx.Assert(failure == null, failure);
        }
    }
}
