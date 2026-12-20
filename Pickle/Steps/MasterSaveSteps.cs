using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static RescueStatue.Steps.CommonSteps;

namespace RescueStatue.Steps
{
    /// <summary>
    /// The master test save (owner decision 2026-12-18 21:11). Every scenario's Background:
    ///
    ///   Given the master test save "rescue-statue-base" is up to date
    ///   And the save "rescue-statue-base" is loaded                       (Pickle's stock step)
    ///   And the loaded map matches the master test map definition
    ///   And a finished rescue statue stands at (100, 100)
    ///
    /// The master is <c>&lt;this mod's folder&gt;/Pickle/Fixtures/rescue-statue-base.rws</c>, built by the
    /// test code from <see cref="MasterMap"/> when needed and stamped with
    /// <c>rescue-statue-base.fingerprint.txt</c> (written last). It is never saved over: the save and
    /// reload step writes a new file of its own in the normal save list and deletes it afterwards.
    ///
    /// Threading: all game access inside OnMain; file work (hashing, copying) runs on the step thread
    /// and touches no game state.
    /// </summary>
    [PickleSteps]
    public class MasterSaveSteps
    {
        private const double LoadTimeoutSeconds = 240;
        private const double SaveTimeoutSeconds = 60;

        /// <summary>Set once the master passed a trial load in this game session, so the trial load runs
        /// once per test run rather than once per scenario.</summary>
        private static bool trialLoadPassed;

        /// <summary>Where the master lives and what the current game is; gathered on the main thread.</summary>
        private sealed class MasterEnv
        {
            public string FixturesDir;
            public string RwsPath;
            public string TmpPath;
            public string StampPath;
            public string GameVersion;
            public List<string> Mods;
        }

        // ====================================================================================
        // The master test save is up to date
        // ====================================================================================

        [Given("the master test save {string} is up to date", TimeoutSeconds = 600)]
        public async Task MasterIsUpToDate(PickleContext ctx, string name)
        {
            ctx.Require(name == MasterMap.Name, $"this mod has one master test save, \"{MasterMap.Name}\"; \"{name}\" is not it");
            MasterEnv env = await OnMain(() => Locate(ctx));

            bool changedAfterBuild;
            string reason = RebuildReason(env, out changedAfterBuild);
            bool built = false;
            if (reason != null)
            {
                await OnMain(() =>
                {
                    if (changedAfterBuild)
                    {
                        Log.Warning($"{LogPrefix}the master was changed after it was built (saved over?): {env.RwsPath}");
                    }

                    Log.Message($"{LogPrefix}building the master test save: {reason}");
                });
                await Build(ctx, env, reason);
                built = true;
            }

            if (built || !trialLoadPassed)
            {
                List<string> problems = await TrialLoad(ctx, env, "master-trial-load-1");
                if (problems.Count > 0 && !built)
                {
                    ctx.Attach("master-trial-load-1", string.Join("\n", problems));
                    string trialReason = "the once-per-run trial load logged an error or a warning involving Rescue Statue, or the map no longer matches the definition (game or mod update?)";
                    await OnMain(() => Log.Message($"{LogPrefix}building the master test save: {trialReason}"));
                    await Build(ctx, env, trialReason);
                    built = true;
                    problems = await TrialLoad(ctx, env, "master-trial-load-2");
                }

                if (problems.Count > 0)
                {
                    ctx.Attach("master-trial-load", string.Join("\n", problems));
                }

                ctx.Require(problems.Count == 0, $"the freshly built master test save {env.RwsPath} does not load cleanly:\n" + string.Join("\n", problems.Take(20)));
                trialLoadPassed = true;
            }

            // Noted for "the master test save ... was not changed".
            TestState state = TestState.Of(ctx);
            state.MasterRwsPath = env.RwsPath;
            state.MasterWriteTimeUtc = File.GetLastWriteTimeUtc(env.RwsPath);

            await OnMain(() => Log.Message($"{LogPrefix}master test save up to date{(built ? " (built in this step)" : string.Empty)}: {env.RwsPath}, fingerprint {MasterMap.Fingerprint}"));

            // Last thing in this step: open the capture for the master load (Pickle's stock
            // 'the save ... is loaded' runs next). It is closed and checked with the log rule in
            // 'the loaded map matches the master test map definition'. The deliberate "changed after
            // it was built" warning above stays outside this window: inside, it would count as ours.
            await OnMain(LogCapture.Start);
        }

        /// <summary>Rules 1 to 4, in order. Null when the master can be used as it is.</summary>
        private static string RebuildReason(MasterEnv env, out bool changedAfterBuild)
        {
            changedAfterBuild = false;
            if (!File.Exists(env.RwsPath))
            {
                return $"the master save is missing ({env.RwsPath})";
            }

            if (!File.Exists(env.StampPath))
            {
                return $"the stamp is missing ({env.StampPath}): the last build did not finish, or the stamp was deleted";
            }

            MasterStamp stamp = MasterStamp.Read(env.StampPath);
            string fingerprint = MasterMap.Fingerprint;
            if (stamp.Fingerprint != fingerprint)
            {
                return $"the definition changed: stamp fingerprint {stamp.Fingerprint ?? "(none)"}, definition fingerprint {fingerprint}";
            }

            string hash = MasterMap.FileSha256(env.RwsPath);
            if (hash != stamp.RwsSha256)
            {
                changedAfterBuild = true;
                return $"the master was changed after it was built (saved over?): file SHA-256 {hash}, stamp {stamp.RwsSha256 ?? "(none)"}";
            }

            if (stamp.GameVersion != env.GameVersion)
            {
                return $"the game version changed: built with {stamp.GameVersion ?? "(none)"}, running {env.GameVersion}";
            }

            if (!stamp.Mods.SequenceEqual(env.Mods, StringComparer.OrdinalIgnoreCase))
            {
                return "the active mod list changed: built with [" + string.Join(", ", stamp.Mods) + "], running [" + string.Join(", ", env.Mods) + "]";
            }

            return null;
        }

        /// <summary>
        /// Builds the master map, saves it with the game's own saver into the save list, copies that
        /// into the fixtures folder (via a .tmp copy, then replaces the master), deletes the save list
        /// copy, and writes the stamp last.
        /// </summary>
        private static async Task Build(PickleContext ctx, MasterEnv env, string reason)
        {
            Directory.CreateDirectory(env.FixturesDir);

            // No valid stamp while a build is under way: a build that dies half-way is redone.
            DeleteIfExists(env.StampPath);
            DeleteIfExists(env.TmpPath);

            BuildResult result = await MasterBuild.BuildMap(ctx);
            string summary = result.Summary;

            // A unique name, so a file left behind by an earlier build is never deleted or reused.
            string buildSaveName = MasterMap.BuildSaveName + "-" + Guid.NewGuid().ToString("N");
            string savePath = await OnMain(() =>
            {
                string path = GenFilePaths.FilePathForSavedGame(buildSaveName);
                ctx.Require(!MasterMap.IsUnder(path, env.FixturesDir), $"the game's save list {path} is inside the fixtures folder; refusing to save there");
                ctx.Require(!File.Exists(path), $"the save {path} already exists; refusing to overwrite it");

                GameDataSaveLoader.SaveGame(buildSaveName);
                return path;
            });

            bool saved = await PollUntil(ctx, () => File.Exists(savePath) && !LongEventHandler.AnyEventNowOrWaiting, SaveTimeoutSeconds);
            ctx.Require(saved, $"building the master: the game did not write {savePath}");

            File.Copy(savePath, env.TmpPath, true);
            File.Move(env.TmpPath, env.RwsPath, true);
            File.Delete(savePath);

            var stamp = new MasterStamp
            {
                Fingerprint = MasterMap.Fingerprint,
                RwsSha256 = MasterMap.FileSha256(env.RwsPath),
                GameVersion = env.GameVersion,
                Mods = env.Mods,
                BuiltUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                Seed = result.Seed,
            };
            stamp.Write(env.StampPath);

            string report = $"reason: {reason}\nseed used: \"{result.Seed}\"\n{summary}\nsaved to {env.RwsPath}, SHA-256 {stamp.RwsSha256}\nstamp {env.StampPath}, fingerprint {stamp.Fingerprint}";
            ctx.Attach("master-build", report);
            await OnMain(() => Log.Message($"{LogPrefix}master test save written: {env.RwsPath}"));
        }

        /// <summary>
        /// Loads the master the way Pickle loads a fixture (a copy in the save list under a fixed
        /// name, loaded, then deleted), and returns the problems: what the log rule fails in the load's
        /// log (errors, warnings involving Rescue Statue), or the map not matching the definition.
        /// Empty means it loads cleanly. Ignored warnings are attached as "&lt;where&gt;-ignored-warnings".
        /// </summary>
        private static async Task<List<string>> TrialLoad(PickleContext ctx, MasterEnv env, string where)
        {
            var problems = new List<string>();
            string trialPath = await OnMain(() => GenFilePaths.FilePathForSavedGame(MasterMap.TrialSaveName));
            ctx.Require(!MasterMap.IsUnder(trialPath, env.FixturesDir), $"the trial copy {trialPath} would be inside the fixtures folder");
            File.Copy(env.RwsPath, trialPath, true);
            try
            {
                await OnMain(LogCapture.Start);
                string loadProblem;
                List<LogLine> logged;
                try
                {
                    loadProblem = await LoadSave(ctx, MasterMap.TrialSaveName);
                }
                finally
                {
                    logged = await OnMain(LogCapture.Stop);
                }

                if (loadProblem != null)
                {
                    problems.Add(loadProblem);
                }

                List<string> failing = await OnMain(() => LogRule.Check(ctx, where, logged));
                problems.AddRange(failing.Select(l => "logged during the load: " + l));
                if (loadProblem == null)
                {
                    List<string> mapProblems = await OnMain(() =>
                    {
                        MasterBuild.QuietTheGame();
                        return MasterBuild.CheckMap(Find.CurrentMap);
                    });
                    problems.AddRange(mapProblems.Select(p => "map: " + p));
                }
            }
            finally
            {
                DeleteIfExists(trialPath);
            }

            await OnMain(() => Log.Message($"{LogPrefix}trial load of the master: {(problems.Count == 0 ? "clean" : problems.Count + " problem(s)")}"));
            return problems;
        }

        // ====================================================================================
        // The loaded map matches the master test map definition
        // ====================================================================================

        [Given("the loaded map matches the master test map definition", TimeoutSeconds = 60)]
        public Task LoadedMapMatches(PickleContext ctx)
        {
            return OnMain(() =>
            {
                // Close the master-load capture opened at the end of the up-to-date step and apply
                // the log rule: errors and warnings involving Rescue Statue are setup errors.
                bool wasCapturing = LogCapture.IsCapturing;
                List<LogLine> logged = LogCapture.Stop();
                ctx.Require(wasCapturing,
                    $"the master load's log was not being captured; run 'the master test save \"{MasterMap.Name}\" is up to date' just before loading the master");
                List<string> failing = LogRule.Check(ctx, "master-load", logged);
                if (failing.Count > 0)
                {
                    ctx.Attach("master-load-log", string.Join("\n", failing));
                }

                ctx.Require(failing.Count == 0,
                    $"loading the master test save logged {failing.Count} error(s) or warning(s) involving Rescue Statue:\n" + string.Join("\n", failing.Take(20)));

                ctx.Require(Current.ProgramState == ProgramState.Playing && Find.CurrentMap != null,
                    "no game is loaded; load the master test save first with 'the save \"" + MasterMap.Name + "\" is loaded'");

                // Some of the build's settings are not kept in a save (the storyteller rebuilds its
                // comps on load), so quiet the game again after every load.
                MasterBuild.QuietTheGame();
                C3Steps.RestoreDevMode();

                List<string> problems = MasterBuild.CheckMap(Find.CurrentMap);
                ctx.Require(problems.Count == 0, "the loaded map does not match the master test map definition:\n" + string.Join("\n", problems));

                Map map = Find.CurrentMap;
                Log.Message($"{LogPrefix}master test map ready: tick {Find.TickManager.TicksGame}, {map.mapPawns.FreeColonistsSpawnedCount} colonist(s)");
            });
        }

        // ====================================================================================
        // The master test save was not changed
        // ====================================================================================

        [Then("the master test save {string} was not changed")]
        public async Task MasterNotChanged(PickleContext ctx, string name)
        {
            ctx.Require(name == MasterMap.Name, $"this mod has one master test save, \"{MasterMap.Name}\"; \"{name}\" is not it");
            MasterEnv env = await OnMain(() => Locate(ctx));
            ctx.Require(File.Exists(env.StampPath), $"the master's stamp {env.StampPath} is missing; run the Background's 'the master test save \"{MasterMap.Name}\" is up to date' first");

            ctx.Assert(File.Exists(env.RwsPath), $"the master test save {env.RwsPath} is gone");
            MasterStamp stamp = MasterStamp.Read(env.StampPath);
            string hash = MasterMap.FileSha256(env.RwsPath);
            ctx.Assert(hash == stamp.RwsSha256, $"the master test save {env.RwsPath} was changed: its SHA-256 is {hash}, the stamp says {stamp.RwsSha256}");

            TestState state = TestState.Of(ctx);
            if (state.MasterWriteTimeUtc.HasValue)
            {
                DateTime now = File.GetLastWriteTimeUtc(env.RwsPath);
                ctx.Assert(now == state.MasterWriteTimeUtc.Value,
                    $"the master test save {env.RwsPath} was written to during the scenario: last write {now:O}, at the Background {state.MasterWriteTimeUtc.Value:O}");
            }
        }

        // ====================================================================================
        // I save and reload the game
        // ====================================================================================

        /// <summary>
        /// Saves the running game to a new file of its own in the normal save list (never the master,
        /// never anywhere in Pickle/Fixtures/), loads it back, deletes it, then looks the statue and
        /// every named pawn up again. Pickle's own save-and-reload is not used: which file it writes is
        /// not documented, and it must never be the master.
        /// </summary>
        [When("I save and reload the game", TimeoutSeconds = 300)]
        public Task SaveAndReload(PickleContext ctx) => SaveAndReloadCore(ctx, null);

        /// <summary>
        /// Like "I save and reload the game", but the statue's saved auto threshold is cut out of the
        /// save file before it is loaded, so the load sees a save made before the setting existed.
        /// </summary>
        [When("I save and reload the game with the statue's saved auto threshold removed", TimeoutSeconds = 300)]
        public Task SaveAndReloadWithoutThreshold(PickleContext ctx) => SaveAndReloadCore(ctx, "autoThreshold");

        /// <summary>Same, for the statue's saved upgrade work (a save from before C3).</summary>
        [When("I save and reload the game with the statue's saved upgrade work removed", TimeoutSeconds = 300)]
        public Task SaveAndReloadWithoutUpgradeWork(PickleContext ctx) => SaveAndReloadCore(ctx, "upgradeWorkDone");

        /// <summary>Removes every saved element of that name from a rescue statue in the save file.
        /// File work only; touches no game state. Returns how many were removed.</summary>
        private static int StripSavedElement(string path, string elementName)
        {
            XDocument doc = XDocument.Load(path, LoadOptions.PreserveWhitespace);
            List<XElement> found = doc.Descendants(elementName)
                .Where(e => e.Parent != null && ((string)e.Parent.Attribute("Class")) == typeof(Building_RescueStatue).FullName)
                .ToList();
            foreach (XElement e in found)
            {
                e.Remove();
            }

            doc.Save(path, SaveOptions.DisableFormatting);
            return found.Count;
        }

        private async Task SaveAndReloadCore(PickleContext ctx, string stripElement)
        {
            MasterEnv env = await OnMain(() => Locate(ctx));
            string saveName = MasterMap.ScenarioSavePrefix + "reload-"
                + DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + "-"
                + Guid.NewGuid().ToString("N").Substring(0, 8);

            string path = await OnMain(() =>
            {
                RequireMap(ctx);
                return GenFilePaths.FilePathForSavedGame(saveName);
            });
            RequireScenarioSaveTarget(ctx, saveName, path, env);

            try
            {
                await OnMain(() => GameDataSaveLoader.SaveGame(saveName));
                bool saved = await PollUntil(ctx, () => File.Exists(path) && !LongEventHandler.AnyEventNowOrWaiting, SaveTimeoutSeconds);
                ctx.Require(saved, $"the game did not write the scenario's save {path}");

                if (stripElement != null)
                {
                    int removed = StripSavedElement(path, stripElement);
                    ctx.Require(removed > 0, $"the save {path} holds no saved {stripElement} for a rescue statue, so there was nothing to remove");
                }

                // The load is checked with the log rule: errors and warnings involving Rescue Statue
                // are test failures (ctx.Assert), other warnings are listed in the report.
                await OnMain(LogCapture.Start);
                string problem;
                List<LogLine> logged;
                try
                {
                    problem = await LoadSave(ctx, saveName);
                }
                finally
                {
                    logged = await OnMain(LogCapture.Stop);
                }

                ctx.Require(problem == null, $"loading the scenario's save {path} back failed: {problem}");
                List<string> failing = await OnMain(() => LogRule.Check(ctx, "save-and-reload", logged));
                ctx.Assert(failing.Count == 0,
                    $"saving and reloading logged {failing.Count} error(s) or warning(s) involving Rescue Statue:\n" + string.Join("\n", failing.Take(20)));
            }
            finally
            {
                DeleteIfExists(path);
            }

            string report = await OnMain(() =>
            {
                MasterBuild.QuietTheGame();
                return RelinkAfterLoad(ctx);
            });
            ctx.Attach("save-and-reload", $"saved to and reloaded from {path} (deleted afterwards)\n{report}");
        }

        /// <summary>A scenario's own save must never be the master or anything in the fixtures folder.</summary>
        private static void RequireScenarioSaveTarget(PickleContext ctx, string saveName, string path, MasterEnv env)
        {
            ctx.Require(!saveName.Equals(MasterMap.Name, StringComparison.OrdinalIgnoreCase)
                && !Path.GetFileNameWithoutExtension(path).Equals(MasterMap.Name, StringComparison.OrdinalIgnoreCase),
                $"refusing to save a scenario under the master's name \"{MasterMap.Name}\"");
            ctx.Require(!MasterMap.IsUnder(path, env.FixturesDir), $"refusing to save a scenario into the fixtures folder: {path}");
            ctx.Require(!File.Exists(path), $"a save called {path} already exists; refusing to write over it");
        }

        /// <summary>Main thread. After a load every object is new: find the statue (one per map) and
        /// each named pawn (by ID) again. Returns a short report.</summary>
        private static string RelinkAfterLoad(PickleContext ctx)
        {
            Map map = RequireMap(ctx);
            TestState state = TestState.Of(ctx);
            var lines = new List<string>();

            if (state.StatueId >= 0)
            {
                List<Building_RescueStatue> statues = map.listerThings.ThingsOfDef(RescueStatueDefOf.RescueStatue).OfType<Building_RescueStatue>().ToList();
                Building_RescueStatue statue = statues.FirstOrDefault(s => s.thingIDNumber == state.StatueId) ?? statues.FirstOrDefault();
                ctx.Require(statue != null, $"after the reload there is no rescue statue on the map (it was id {state.StatueId})");
                state.Statue = statue;
                state.StatueId = statue.thingIDNumber;
                lines.Add($"statue {statue.ThingID} at {DescribeCell(statue.Position)}");
            }

            if (state.Pawns.Count > 0)
            {
                var byId = new Dictionary<int, Pawn>();
                foreach (Pawn p in PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead)
                {
                    byId[p.thingIDNumber] = p;
                }

                foreach (Corpse corpse in map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse).OfType<Corpse>())
                {
                    if (corpse.InnerPawn != null)
                    {
                        byId[corpse.InnerPawn.thingIDNumber] = corpse.InnerPawn;
                    }
                }

                foreach (TestPawn tp in state.Pawns.Values)
                {
                    ctx.Require(byId.TryGetValue(tp.Id, out Pawn pawn), $"after the reload pawn \"{tp.Name}\" (id {tp.Id}) can't be found");
                    tp.Pawn = pawn;
                    lines.Add($"\"{tp.Name}\" = {DescribePawn(pawn)}");
                }
            }

            return string.Join("\n", lines);
        }

        // ====================================================================================
        // Helpers
        // ====================================================================================

        /// <summary>Main thread. This mod's fixtures folder (the one Pickle's fixture step searches),
        /// the master's file paths, the game version and the active mods in load order.</summary>
        private static MasterEnv Locate(PickleContext ctx)
        {
            ModContentPack mod = LoadedModManager.RunningModsListForReading
                .FirstOrDefault(m => string.Equals(m.PackageId, MasterMap.PackageId, StringComparison.OrdinalIgnoreCase));
            ctx.Require(mod != null, $"the mod {MasterMap.PackageId} is not among the running mods, so its fixtures folder can't be found");

            string dir = Path.Combine(mod.RootDir, "Pickle", "Fixtures");
            return new MasterEnv
            {
                FixturesDir = dir,
                RwsPath = MasterMap.RwsPath(dir),
                TmpPath = MasterMap.TmpPath(dir),
                StampPath = MasterMap.StampPath(dir),
                GameVersion = VersionControl.CurrentVersionStringWithRev,
                Mods = LoadedModManager.RunningModsListForReading.Select(m => m.PackageId).ToList(),
            };
        }

        /// <summary>
        /// Loads a save from the normal save list by name and waits until the new game is playing on a
        /// map with nothing loading. Returns null on success, otherwise what went wrong.
        /// </summary>
        private static async Task<string> LoadSave(PickleContext ctx, string saveName)
        {
            Game before = await OnMain(() =>
            {
                Game g = Current.Game;
                GameDataSaveLoader.LoadGame(saveName);
                return g;
            });

            bool settled = await PollUntil(ctx, () =>
            {
                if (LongEventHandler.AnyEventNowOrWaiting)
                {
                    return false;
                }

                // Loaded, or the load failed and the game went back to the main menu (no game).
                // Between the scenes of a load from the menu the state can still read Entry, but
                // by then the new Game already exists.
                return (Current.ProgramState == ProgramState.Entry && Current.Game == null)
                    || (Current.ProgramState == ProgramState.Playing && Current.Game != null && !ReferenceEquals(Current.Game, before) && Find.CurrentMap != null);
            }, LoadTimeoutSeconds, framesBetween: 10);

            if (!settled)
            {
                return $"the save \"{saveName}\" did not load in time: " + await OnMain(MasterBuild.DescribeGameState);
            }

            bool ok = await OnMain(() => Current.ProgramState == ProgramState.Playing && Find.CurrentMap != null);
            if (!ok)
            {
                return $"the save \"{saveName}\" did not load: " + await OnMain(MasterBuild.DescribeGameState);
            }

            await ctx.WaitFrames(10);
            await OnMain(MasterBuild.CloseDialogs);
            return null;
        }

        private static void DeleteIfExists(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
