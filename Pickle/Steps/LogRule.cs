using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using RimWorks.Pickle;
using Verse;

namespace RescueStatue.Steps
{
    /// <summary>
    /// The one log rule every log check in the steps uses (owner decision 2026-12-18 21:50; see
    /// specs/001-rescue-statue/qa-report.md, "Log rule: ignore RimWorld's own warnings, fail on ours"):
    ///
    ///  - every error fails, whichever mod or DLC caused it;
    ///  - a warning fails only if its text or stack trace contains one of this mod's markers
    ///    (ordinal, case-insensitive substring);
    ///  - every other warning is ignored, but attached to the report with a count (even 0), so the
    ///    report always shows the check ran.
    ///
    /// No regex and no ignore list. A marker that wrongly matches a vanilla warning is reported to QA
    /// and the Lead Developer, never loosened here quietly.
    ///
    /// Main thread only (the markers are read from the loaded mods and defs).
    /// </summary>
    internal static class LogRule
    {
        /// <summary>The mod's name as players see it (marker 6).</summary>
        private const string ModName = "Rescue Statue";

        /// <summary>Covers the mod's namespace, the test steps' namespace RescueStatue.Steps (and so
        /// the "[RescueStatue tests] " log prefix), the defNames, text keys and texture paths (marker 1).</summary>
        private const string NameMarker = "RescueStatue";

        /// <summary>Stack lines kept per failing warning in the report.</summary>
        private const int StackLinesShown = 15;

        private static List<string> markers;

        /// <summary>The markers, built once after mods load.</summary>
        public static IReadOnlyList<string> Markers => markers ??= BuildMarkers();

        /// <summary>
        /// Applies the rule to <paramref name="lines"/>. Attaches every ignored warning to the report as
        /// "&lt;where&gt;-ignored-warnings" (with the count, even 0) and returns the failing lines
        /// (errors plus warnings involving Rescue Statue), formatted for a failure message. Each caller
        /// decides what kind of failure that is.
        /// </summary>
        public static List<string> Check(PickleContext ctx, string where, IEnumerable<LogLine> lines)
        {
            IReadOnlyList<string> marks = Markers;
            var failing = new List<string>();
            var ignored = new List<LogLine>();
            int errors = 0, ours = 0;

            foreach (LogLine line in lines ?? Enumerable.Empty<LogLine>())
            {
                if (line == null)
                {
                    continue;
                }

                if (line.Kind == LogLineKind.Error)
                {
                    errors++;
                    failing.Add($"error ({line.Source}): {line.Text.Trim()}" + StackExcerpt(line));
                    continue;
                }

                string marker = MatchingMarker(line, marks);
                if (marker != null)
                {
                    ours++;
                    failing.Add($"warning involving Rescue Statue ({line.Source}; matched \"{marker}\"): {line.Text.Trim()}" + StackExcerpt(line));
                }
                else
                {
                    ignored.Add(line);
                }
            }

            var sb = new StringBuilder();
            sb.Append(ignored.Count).Append(" warning(s) ignored (they don't involve Rescue Statue: RimWorld's own, a DLC's or another mod's)");
            sb.Append("; ").Append(errors).Append(" error(s) and ").Append(ours).Append(" warning(s) involving Rescue Statue counted as failures.");
            for (int i = 0; i < ignored.Count; i++)
            {
                sb.Append('\n').Append(i + 1).Append(". (").Append(ignored[i].Source).Append(") ").Append(ignored[i].Text.Trim());
            }

            ctx.Attach(where + "-ignored-warnings", sb.ToString());
            return failing;
        }

        /// <summary>The first marker found in the line's text or stack trace, or null.</summary>
        private static string MatchingMarker(LogLine line, IReadOnlyList<string> marks)
        {
            foreach (string m in marks)
            {
                if (line.Text.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0
                    || line.StackTrace.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return m;
                }
            }

            return null;
        }

        private static string StackExcerpt(LogLine line)
        {
            if (string.IsNullOrWhiteSpace(line.StackTrace))
            {
                return string.Empty;
            }

            string[] frames = line.StackTrace.Split('\n').Select(f => f.TrimEnd('\r')).Where(f => f.Trim().Length > 0).ToArray();
            string shown = string.Join("\n", frames.Take(StackLinesShown).Select(f => "      " + f.Trim()));
            return "\n    stack:\n" + shown + (frames.Length > StackLinesShown ? $"\n      ({frames.Length - StackLinesShown} more frame(s))" : string.Empty);
        }

        /// <summary>
        /// Markers 1 to 6 from the qa-report: "RescueStatue"; the package ID; the mod's folder name and
        /// its full RootDir (with both slash kinds); the defName of every def this mod adds; the names
        /// of the assemblies it loads; its name "Rescue Statue".
        /// </summary>
        private static List<string> BuildMarkers()
        {
            var set = new List<string>();

            void Add(string m)
            {
                if (!string.IsNullOrWhiteSpace(m) && !set.Contains(m, StringComparer.OrdinalIgnoreCase))
                {
                    set.Add(m);
                }
            }

            Add(NameMarker);
            Add(MasterMap.PackageId);

            ModContentPack mod = LoadedModManager.RunningModsListForReading
                .FirstOrDefault(m => string.Equals(m.PackageId, MasterMap.PackageId, StringComparison.OrdinalIgnoreCase));
            if (mod != null)
            {
                Add(mod.FolderName);
                if (!string.IsNullOrEmpty(mod.RootDir))
                {
                    Add(mod.RootDir);
                    Add(mod.RootDir.Replace('\\', '/'));
                    Add(mod.RootDir.Replace('/', '\\'));
                }

                foreach (Def def in mod.AllDefs)
                {
                    Add(def?.defName);
                }

                foreach (Assembly asm in mod.assemblies?.loadedAssemblies ?? new List<Assembly>())
                {
                    Add(asm?.GetName().Name);
                }
            }

            Add(ModName);
            return set;
        }
    }
}
