using System;
using System.Collections.Generic;
using HarmonyLib;
using Verse;

namespace RescueStatue.Steps
{
    /// <summary>
    /// Collects every error and warning the game logs while a capture is open, through Harmony
    /// postfixes on Log.Error(string) and Log.Warning(string) (ErrorOnce and WarningOnce end up in
    /// them). Used by the master save's trial load to see whether it loads cleanly. Lives only in
    /// the steps DLL. Main thread only.
    /// </summary>
    internal static class LogCapture
    {
        private const string HarmonyId = "rescuestatue.pickle-steps.log";
        private static bool patched;
        private static volatile bool capturing;
        private static readonly List<string> Captured = new List<string>();

        /// <summary>Installs the patches once per process, clears what was captured and starts capturing.</summary>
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
                harmony.Patch(error, postfix: new HarmonyMethod(typeof(LogCapture), nameof(ErrorPostfix)));
                harmony.Patch(warning, postfix: new HarmonyMethod(typeof(LogCapture), nameof(WarningPostfix)));
                patched = true;
            }

            lock (Captured)
            {
                Captured.Clear();
            }

            capturing = true;
        }

        /// <summary>Stops capturing and returns what was logged since <see cref="Start"/>.</summary>
        public static List<string> Stop()
        {
            capturing = false;
            lock (Captured)
            {
                return new List<string>(Captured);
            }
        }

        // The game can log from other threads, so the list is locked.
        private static void ErrorPostfix(string __0) => Add("error: " + __0);

        private static void WarningPostfix(string __0) => Add("warning: " + __0);

        private static void Add(string line)
        {
            if (!capturing)
            {
                return;
            }

            lock (Captured)
            {
                Captured.Add(line);
            }
        }
    }
}
