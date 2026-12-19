using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace RescueStatue.Steps
{
    /// <summary>The two kinds of log line the log rule looks at. Plain messages are never captured.</summary>
    internal enum LogLineKind
    {
        Error,
        Warning,
    }

    /// <summary>One captured error or warning: its kind, its text and its stack trace.</summary>
    internal sealed class LogLine
    {
        public LogLineKind Kind;
        public string Text;
        public string StackTrace;

        /// <summary>Where it came from ("Log.Error", "Log.Warning", "Unity Exception", "startup log"...),
        /// for the report.</summary>
        public string Source;

        public LogLine(LogLineKind kind, string text, string stackTrace, string source)
        {
            Kind = kind;
            Text = text ?? string.Empty;
            StackTrace = stackTrace ?? string.Empty;
            Source = source;
        }
    }

    /// <summary>
    /// Collects every error and warning the game logs while a capture is open, for <see cref="LogRule"/>.
    /// Two routes:
    ///  - Harmony patches on Log.Error(string) and Log.Warning(string) (ErrorOnce and WarningOnce end up
    ///    in them); the stack trace is taken at capture time, without this class's own frames.
    ///  - Unity's threaded log callback, for errors the game prints through Unity (LogType.Error,
    ///    Exception, Assert) without going through Log.Error.
    /// A line that arrives by both routes counts once: Unity callbacks raised while Log.Error or
    /// Log.Warning is running on the same thread are skipped, and an error whose text matches one
    /// already captured from the other route is merged with it.
    ///
    /// Lives only in the steps DLL. Start and Stop on the main thread; the callbacks may run on any
    /// thread, so the list is locked.
    /// </summary>
    internal static class LogCapture
    {
        private const string HarmonyId = "rescuestatue.pickle-steps.log";
        private static readonly string OwnFramePrefix = typeof(LogCapture).FullName;

        private static bool patched;
        private static volatile bool capturing;
        private static readonly List<Entry> Captured = new List<Entry>();

        /// <summary>How deep this thread is inside Log.Error / Log.Warning (Unity callbacks raised
        /// from in there are the same line).</summary>
        [ThreadStatic]
        private static int insideLogCall;

        private sealed class Entry
        {
            public LogLine Line;
            public bool FromUnity;
            public bool Paired;
        }

        /// <summary>Installs the patches and the Unity callback once per process, clears what was
        /// captured and starts capturing.</summary>
        public static void Start()
        {
            if (!patched)
            {
                var error = AccessTools.Method(typeof(Log), nameof(Log.Error), new[] { typeof(string) });
                var warning = AccessTools.Method(typeof(Log), nameof(Log.Warning), new[] { typeof(string) });
                if (error == null || warning == null)
                {
                    throw new InvalidOperationException("Log.Error(string) or Log.Warning(string) was not found; the log capture can't be installed");
                }

                var harmony = new Harmony(HarmonyId);
                var prefix = new HarmonyMethod(typeof(LogCapture), nameof(EnterPrefix));
                var finalizer = new HarmonyMethod(typeof(LogCapture), nameof(LeaveFinalizer));
                harmony.Patch(error, prefix: prefix, postfix: new HarmonyMethod(typeof(LogCapture), nameof(ErrorPostfix)), finalizer: finalizer);
                harmony.Patch(warning, prefix: prefix, postfix: new HarmonyMethod(typeof(LogCapture), nameof(WarningPostfix)), finalizer: finalizer);
                Application.logMessageReceivedThreaded += OnUnityLog;
                patched = true;
            }

            lock (Captured)
            {
                Captured.Clear();
            }

            capturing = true;
        }

        /// <summary>True while a capture is open.</summary>
        public static bool IsCapturing => capturing;

        /// <summary>Stops capturing and returns what was logged since <see cref="Start"/>.</summary>
        public static List<LogLine> Stop()
        {
            capturing = false;
            lock (Captured)
            {
                return Captured.Select(e => e.Line).ToList();
            }
        }

        private static void EnterPrefix() => insideLogCall++;

        private static Exception LeaveFinalizer(Exception __exception)
        {
            insideLogCall = Math.Max(0, insideLogCall - 1);
            return __exception;
        }

        private static void ErrorPostfix(string __0) => AddFromLog(LogLineKind.Error, __0, "Log.Error");

        private static void WarningPostfix(string __0) => AddFromLog(LogLineKind.Warning, __0, "Log.Warning");

        private static void AddFromLog(LogLineKind kind, string text, string source)
        {
            if (!capturing)
            {
                return;
            }

            Add(new LogLine(kind, text, CurrentStackTrace(), source), fromUnity: false);
        }

        private static void OnUnityLog(string condition, string stackTrace, LogType type)
        {
            if (!capturing || insideLogCall > 0)
            {
                return;
            }

            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)
            {
                return;
            }

            Add(new LogLine(LogLineKind.Error, condition, stackTrace, "Unity " + type), fromUnity: true);
        }

        private static void Add(LogLine line, bool fromUnity)
        {
            lock (Captured)
            {
                if (line.Kind == LogLineKind.Error)
                {
                    // The same error by the other route (for example an exception Unity reports and
                    // the game then passes to Log.Error): count it once.
                    string text = line.Text.Trim();
                    Entry twin = Captured.FirstOrDefault(e => !e.Paired && e.FromUnity != fromUnity
                        && e.Line.Kind == LogLineKind.Error && SameError(e.Line.Text.Trim(), text));
                    if (twin != null)
                    {
                        twin.Paired = true;
                        return;
                    }
                }

                Captured.Add(new Entry { Line = line, FromUnity = fromUnity });
            }
        }

        private static bool SameError(string a, string b)
        {
            if (a.Length == 0 || b.Length == 0)
            {
                return a.Length == b.Length;
            }

            return a.StartsWith(b, StringComparison.Ordinal) || b.StartsWith(a, StringComparison.Ordinal);
        }

        /// <summary>The current stack, without this class's own frames (they name this mod's
        /// namespace and would make every warning look like ours) and without the frame that reads it.</summary>
        private static string CurrentStackTrace()
        {
            string raw = Environment.StackTrace ?? string.Empty;
            IEnumerable<string> frames = raw.Split('\n')
                .Select(l => l.TrimEnd('\r'))
                .Where(l => l.Trim().Length > 0
                    && l.IndexOf(OwnFramePrefix, StringComparison.Ordinal) < 0
                    && l.IndexOf("System.Environment.get_StackTrace", StringComparison.Ordinal) < 0);
            return string.Join("\n", frames);
        }
    }
}
