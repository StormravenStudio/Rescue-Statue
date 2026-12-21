using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using RimWorld.Planet;
using Verse;
using static RescueStatue.Steps.CommonSteps;

namespace RescueStatue.Steps
{
    /// <summary>
    /// Builds the master test map from <see cref="MasterMap"/> (owner decision 2026-12-18 21:11), and the
    /// checks and tidying shared by the build, the trial load and every scenario's load.
    ///
    /// This was the per-scenario ground setup (the "fresh test map", "area is cleared", "starting
    /// colonists wait drafted" and "no animals of its own" steps). Those step texts are retired: no
    /// feature uses them since the master test save; the code runs here in one go instead.
    ///
    /// The new game uses the game's own dev "quick test" path (Root_Play.SetupForQuickTestPlay, then
    /// PageUtility.InitGameStart), queued as a long event from the main menu, with a fixed random seed,
    /// a temperate forest tile, summer, and a 200 by 200 map. Once it is playing, the storyteller's
    /// incident makers are removed, the game is paused and stays paused.
    ///
    /// Threading: every method that touches the game is either main-thread only (says so) or does
    /// all its game access inside OnMain.
    /// </summary>
    internal static class MasterBuild
    {
        private const double MenuTimeoutSeconds = 60;
        private const double GenerationTimeoutSeconds = 270;

        /// <summary>Set by the queued long event if the quick-test setup throws.</summary>
        private static volatile string generationError;

        public static CellRect PenRect => CellRect.FromLimits(new IntVec3(MasterMap.PenMinX, 0, MasterMap.PenMinZ), new IntVec3(MasterMap.PenMaxX, 0, MasterMap.PenMaxZ));

        public static CellRect AreaRect => CellRect.FromLimits(new IntVec3(MasterMap.AreaMinX, 0, MasterMap.AreaMinZ), new IntVec3(MasterMap.AreaMaxX, 0, MasterMap.AreaMaxZ));

        // ====================================================================================
        // The build
        // ====================================================================================

        /// <summary>
        /// Starts a new quick-test game with the definition's values and turns it into the master map:
        /// drop pods landed, other pawns removed, pen cleared and the colonists parked in it drafted,
        /// colony animals removed, test area cleared, paused, dialogs closed, then checked against the
        /// definition (setup error if it doesn't match). Returns a short summary for the report and the
        /// world seed actually used (checked to equal the definition's).
        /// </summary>
        public static async Task<BuildResult> BuildMap(PickleContext ctx)
        {
            // 1. Leave any running game for the main menu, and wait until nothing is loading.
            bool inGame = await OnMain(() =>
            {
                bool result = Current.ProgramState != ProgramState.Entry || Current.Game != null;
                Log.Message($"{LogPrefix}building the master: before leaving for the main menu (inGame {result}): {DescribeGameState()}");
                return result;
            });
            if (inGame)
            {
                await OnMain(() => GenScene.GoToMainMenu());
                await OnMain(() => Log.Message($"{LogPrefix}building the master: after GoToMainMenu: {DescribeGameState()}"));
            }

            Stopwatch menuClock = Stopwatch.StartNew();
            int lastLogged = 0;
            bool atMenu = await PollUntil(ctx, () =>
            {
                if (Current.ProgramState == ProgramState.Entry && Current.Game == null && !LongEventHandler.AnyEventNowOrWaiting)
                {
                    return true;
                }

                int slot = (int)(menuClock.Elapsed.TotalSeconds / 10);
                if (slot > lastLogged)
                {
                    lastLogged = slot;
                    Log.Message($"{LogPrefix}building the master: still waiting for the main menu after {slot * 10} s: {DescribeGameState()}");
                }

                return false;
            }, MenuTimeoutSeconds);
            ctx.Require(atMenu, "building the master: the game did not get back to the main menu in time: " + await OnMain(DescribeGameState));

            // 2. Queue the quick-test setup and the game start, as the dev "quick test" button does.
            generationError = null;
            await OnMain(() =>
            {
                LongEventHandler.QueueLongEvent(SetUpTestGame, "GeneratingMap", false, null);
                Log.Message($"{LogPrefix}building the master: QueueLongEvent returned: {DescribeGameState()}");
            });

            // 3. Wait until the game is playing on a map, with nothing loading.
            // A plain timer thread logs too, without OnMain: tells a frozen main thread from unanswered posts.
            Stopwatch genClock = Stopwatch.StartNew();
            int lastPollLogged = 0;
            bool playing;
            using (var timer = new System.Threading.Timer(_ =>
                Log.Message($"{LogPrefix}(timer thread) {genClock.Elapsed.TotalSeconds:F0} s since the test game setup was queued"),
                null, 10000, 10000))
            {
                playing = await PollUntil(ctx, () =>
                {
                    if (generationError != null)
                    {
                        return true;
                    }

                    int slot = (int)(genClock.Elapsed.TotalSeconds / 10);
                    if (slot > lastPollLogged)
                    {
                        lastPollLogged = slot;
                        Log.Message($"{LogPrefix}building the master: poll at {slot * 10} s waiting for the test game: {DescribeGameState()}");
                    }

                    return Current.ProgramState == ProgramState.Playing
                        && Find.CurrentMap != null
                        && !LongEventHandler.AnyEventNowOrWaiting;
                }, GenerationTimeoutSeconds, framesBetween: 10);
            }

            ctx.Require(generationError == null, "building the master: setting up the test game failed: " + generationError);
            ctx.Require(playing, "building the master: the test game did not start in time: " + await OnMain(DescribeGameState));

            // Let dialogs queued with ExecuteWhenFinished (the scenario's intro) open, then tidy up.
            await ctx.WaitFrames(10);
            string seed = await OnMain(() =>
            {
                // The fingerprint hashes the definition, not the built world, so check here that the
                // world really was made from the definition's seed.
                string used = Find.World.info.seedString;
                ctx.Require(used == MasterMap.WorldSeedString,
                    $"building the master: the world was generated with seed \"{used}\", not the definition's \"{MasterMap.WorldSeedString}\"");

                Map map = Find.CurrentMap;
                ctx.Require(map.Size.x == MasterMap.MapSize && map.Size.z == MasterMap.MapSize,
                    $"building the master: the map is {map.Size.x} by {map.Size.z}, not {MasterMap.MapSize} by {MasterMap.MapSize}");
                QuietTheGame();
                return used;
            });

            // The starting colonists arrive in drop pods: run the game until they have all landed.
            int ranTicks = await RunUntilColonistsLanded(ctx);

            string summary = await OnMain(() => ShapeTheMap(ctx, ranTicks));
            await ctx.WaitFrames(5);
            await OnMain(() =>
            {
                QuietTheGame();
                List<string> problems = CheckMap(Find.CurrentMap);
                ctx.Require(problems.Count == 0, "building the master: the built map does not match the master test map definition:\n" + string.Join("\n", problems));
            });

            return new BuildResult { Summary = summary, Seed = seed };
        }

        /// <summary>Main thread. Everything after the landing: other pawns, pen, colonists, animals,
        /// test area. Returns the build summary.</summary>
        private static string ShapeTheMap(PickleContext ctx, int ranTicks)
        {
            Map map = Find.CurrentMap;
            Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
            ctx.Require(!map.listerThings.AllThings.Any(IsArrivalVehicle), $"building the master: the starting colonists were still arriving after {ranTicks} ticks");

            int removed = 0;
            foreach (Pawn p in map.mapPawns.AllPawnsSpawned.ToList())
            {
                if (p.Faction != Faction.OfPlayer)
                {
                    p.Destroy(DestroyMode.Vanish);
                    removed++;
                }
            }

            ctx.Require(map.mapPawns.FreeColonistsSpawnedCount >= 1, "building the master: the test colony has no free colonists");
            if (ModsConfig.IdeologyActive)
            {
                ctx.Require(Faction.OfPlayer.ideos?.PrimaryIdeo != null, "building the master: Ideology is active but the test colony has no primary ideoligion");
            }

            int penThings = ClearArea(ctx, map, PenRect, keepColonists: true);
            int colonists = ParkColonists(ctx, map, PenRect);
            int animals = RemoveColonyAnimals(map);
            int areaThings = ClearArea(ctx, map, AreaRect, keepColonists: false);

            Tile tile = Find.WorldGrid[map.Tile];
            string summary = $"seed \"{Find.World.info.seedString}\", tile {map.Tile}, biome {tile.PrimaryBiome?.defName}, "
                + $"hilliness {tile.hilliness}, map {map.Size.x} by {map.Size.z}, "
                + $"{colonists} colonist(s) parked drafted in the pen, {removed} other pawn(s) removed, {animals} colony animal(s) removed, "
                + $"{penThings} thing(s) cleared from the pen, {areaThings} from the test area, "
                + $"ran {ranTicks} ticks for the landing, tick {Find.TickManager.TicksGame}";
            Log.Message(LogPrefix + "master test map built: " + summary);
            return summary;
        }

        /// <summary>Ticks the game (paused or not) until colonists are on the map, nothing is still
        /// falling or waiting in a pod, and the colonist count has held for one rare-tick interval.
        /// Returns how many ticks it ran.</summary>
        private static async Task<int> RunUntilColonistsLanded(PickleContext ctx)
        {
            const int MaxTicks = 5000;
            const int StableTicks = 250;
            int ran = 0;
            int lastCount = -1;
            int stableFor = 0;
            while (true)
            {
                bool done = await OnMain(() =>
                {
                    Map map = Find.CurrentMap;
                    for (int i = 0; i < 60 && ran < MaxTicks; i++)
                    {
                        int count = map.mapPawns.FreeColonistsSpawnedCount;
                        bool arriving = map.listerThings.AllThings.Any(IsArrivalVehicle);
                        if (count > 0 && !arriving && count == lastCount)
                        {
                            stableFor++;
                            if (stableFor >= StableTicks)
                            {
                                return true;
                            }
                        }
                        else
                        {
                            stableFor = 0;
                        }

                        lastCount = count;
                        Find.TickManager.DoSingleTick();
                        ran++;
                    }

                    return ran >= MaxTicks;
                });

                if (done)
                {
                    return ran;
                }

                await ctx.WaitFrames(1);
            }
        }

        /// <summary>A skyfaller or a landed pod that hasn't opened yet.</summary>
        private static bool IsArrivalVehicle(Thing t)
        {
            if (t is Skyfaller)
            {
                return true;
            }

            string cls = t.def.thingClass?.Name ?? string.Empty;
            return cls.Contains("DropPod") || cls.Contains("ActiveTransporter");
        }

        /// <summary>Runs inside a long event on the main thread, at the main menu.</summary>
        private static void SetUpTestGame()
        {
            try
            {
                Stopwatch sw = Stopwatch.StartNew();
                void Step(string what) => Log.Message($"{LogPrefix}SetUpTestGame: {what} (+{sw.ElapsedMilliseconds} ms)");
                Step("entered");
                Rand.PushState(MasterMap.WorldSeed);
                try
                {
                    SetupForQuickTestPlayWithSeed(MasterMap.WorldSeedString, Step);
                    Find.GameInitData.mapSize = MasterMap.MapSize;
                    Find.GameInitData.startingSeason = Season.Summer;
                    PlanetTile tile = FindTestTile();
                    Step($"tile search done, tile {(tile.Valid ? tile.ToString() : "none found")}");
                    if (tile.Valid)
                    {
                        Find.GameInitData.startingTile = tile;
                    }
                }
                finally
                {
                    Rand.PopState();
                }

                Step("calling InitGameStart");
                PageUtility.InitGameStart();
                Step("InitGameStart returned");
            }
            catch (Exception ex)
            {
                generationError = ex.ToString();
                Log.Error($"{LogPrefix}setting up the test game failed: {ex}");
            }
        }

        /// <summary>
        /// Main thread, at the main menu. RimWorld 1.7's Root_Play.SetupForQuickTestPlay, step for step,
        /// with one change: the world is generated from <paramref name="seedString"/> instead of
        /// GenText.RandomSeedString() (the first test run got the random seed "akio"). The other
        /// arguments are the vanilla quick-test ones: planet coverage 0.3, rainfall, temperature,
        /// population and landmark density all value 3, default factions, no pollution. The starting
        /// tile and map size it picks are overridden by the caller.
        /// </summary>
        private static void SetupForQuickTestPlayWithSeed(string seedString, Action<string> step)
        {
            Current.ProgramState = ProgramState.Entry;
            Game.ClearCaches();
            Current.Game = new Game();
            Current.Game.InitData = new GameInitData();
            Current.Game.Scenario = ScenarioDefOf.Crashlanded.scenario;
            Find.Scenario.PreConfigure();
            Current.Game.storyteller = new Storyteller(StorytellerDefOf.Cassandra, DifficultyDefOf.Rough);
            step("Game created");
            Current.Game.World = WorldGenerator.GenerateWorld(0.3f, seedString,
                (OverallRainfall)3, (OverallTemperature)3, (OverallPopulation)3, (LandmarkDensity)3, null, 0f);
            step($"world generated, seed \"{Find.World.info.seedString}\"");
            Find.GameInitData.ChooseRandomStartingTile();
            Find.GameInitData.mapSize = 250;
            Find.Scenario.PostIdeoChosen();
            step("random starting tile chosen, scenario configured");
        }

        /// <summary>The first flat or gently hilly temperate forest tile a colony can be founded on,
        /// so every run lands on the same kind of ground. Invalid if the world has none.</summary>
        private static PlanetTile FindTestTile()
        {
            WorldGrid grid = Find.WorldGrid;
            PlanetLayer surface = grid.Surface;
            for (int i = 0; i < surface.TilesCount; i++)
            {
                PlanetTile tile = new PlanetTile(i, surface);
                Tile info = grid[tile];
                if (info.PrimaryBiome != BiomeDefOf.TemperateForest)
                {
                    continue;
                }

                if (info.hilliness != global::RimWorld.Planet.Hilliness.Flat && info.hilliness != global::RimWorld.Planet.Hilliness.SmallHills)
                {
                    continue;
                }

                if (TileFinder.IsValidTileForNewSettlement(tile))
                {
                    return tile;
                }
            }

            return PlanetTile.Invalid;
        }

        // ====================================================================================
        // Clearing an area, parking colonists, removing animals (main thread)
        // ====================================================================================

        /// <summary>The terrain the pen and test area are cleared to. Fertility 0, so no grass or other
        /// plant can grow back into the cleared cells between building the master and loading it.</summary>
        private static TerrainDef TestTerrain() => DefDatabase<TerrainDef>.GetNamed(MasterMap.AreaTerrain);

        /// <summary>Main thread. Clears an inclusive rectangle to bare, unroofed, unfogged Concrete with
        /// nothing on it. With <paramref name="keepColonists"/>, free colonists inside are left where
        /// they are; otherwise a colonist inside is a setup error. Returns how many things it removed.</summary>
        private static int ClearArea(PickleContext ctx, Map map, CellRect rect, bool keepColonists)
        {
            if (!keepColonists)
            {
                // A colonist inside would be destroyed with everything else: that's broken setup.
                foreach (Pawn p in map.mapPawns.FreeColonistsSpawned)
                {
                    ctx.Require(!rect.Contains(p.Position), $"building the master: colonist {DescribePawn(p)} is inside the area to clear");
                }
            }

            // A few passes, in case removing something drops what it held into the area.
            int things = 0;
            for (int pass = 0; pass < 3; pass++)
            {
                var seen = new HashSet<Thing>();
                foreach (IntVec3 c in rect)
                {
                    foreach (Thing t in c.GetThingList(map).ToList())
                    {
                        if (t is Pawn colonist && colonist.IsFreeColonist)
                        {
                            ctx.Require(keepColonists, $"building the master: colonist {DescribePawn(colonist)} appeared inside the area while clearing it");
                            continue;
                        }

                        if (!seen.Add(t) || t.Destroyed || !t.Spawned)
                        {
                            continue;
                        }

                        if (t.def.destroyable)
                        {
                            t.Destroy(DestroyMode.Vanish);
                        }
                        else
                        {
                            t.DeSpawn(DestroyMode.Vanish);
                        }

                        things++;
                    }

                    if (pass == 0)
                    {
                        Zone zone = map.zoneManager.ZoneAt(c);
                        zone?.RemoveCell(c);
                        map.terrainGrid.SetTerrain(c, TestTerrain());
                        map.roofGrid.SetRoof(c, null);
                        map.fogGrid.Unfog(c);
                    }
                }

                if (seen.Count == 0)
                {
                    break;
                }
            }

            Log.Message($"{LogPrefix}cleared {DescribeCell(rect.Min)} to {DescribeCell(rect.Max)}: {things} thing(s) removed");
            return things;
        }

        /// <summary>Main thread. Moves each free colonist to its own standable cell in the pen and
        /// drafts them. Not despawned: an empty colony can set off the game-over check.</summary>
        private static int ParkColonists(PickleContext ctx, Map map, CellRect rect)
        {
            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned.ToList();
            var cells = rect.Cells.Where(c => c.Standable(map) && (c.GetFirstPawn(map) == null || colonists.Contains(c.GetFirstPawn(map)))).ToList();
            ctx.Require(cells.Count >= colonists.Count, $"building the master: the pen has {cells.Count} free standable cell(s) for {colonists.Count} colonist(s)");

            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn p = colonists[i];
                ctx.Require(p.drafter != null, $"building the master: starting colonist {DescribePawn(p)} can't be drafted");
                p.jobs?.StopAll();
                p.pather?.StopDead();
                p.Position = cells[i];
                p.Notify_Teleported(true, true);
                p.drafter.Drafted = true;
                ctx.Require(p.Drafted, $"building the master: starting colonist {DescribePawn(p)} did not stay drafted");
            }

            Log.Message($"{LogPrefix}parked {colonists.Count} starting colonist(s) drafted in {DescribeCell(rect.Min)} to {DescribeCell(rect.Max)}");
            return colonists.Count;
        }

        /// <summary>Main thread. Destroys every player-owned animal on the map.</summary>
        private static int RemoveColonyAnimals(Map map)
        {
            List<Pawn> animals = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).Where(p => p.RaceProps.Animal).ToList();
            foreach (Pawn p in animals)
            {
                p.Destroy(DestroyMode.Vanish);
            }

            Log.Message($"{LogPrefix}removed {animals.Count} colony animal(s)");
            return animals.Count;
        }

        // ====================================================================================
        // Shared with the load steps (main thread)
        // ====================================================================================

        /// <summary>Main thread. Pauses the game, removes the storyteller's incident makers (the
        /// storyteller rebuilds them from its def on every load) and closes dialogs.</summary>
        public static void QuietTheGame()
        {
            Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;

            // No incidents: without its comps the storyteller fires nothing.
            Find.Storyteller.storytellerComps.Clear();
            Find.Storyteller.incidentQueue.Clear();

            CloseDialogs();
        }

        /// <summary>
        /// Main thread. Everything about the current map that the definition promises: size, colonists
        /// drafted in the pen, no colony animals, no other pawns, the test area clear, a primary
        /// ideoligion with Ideology. Returns the problems found (bad cells capped at 10); empty means it
        /// matches.
        /// </summary>
        public static List<string> CheckMap(Map map)
        {
            var problems = new List<string>();
            if (map == null)
            {
                problems.Add("there is no current map");
                return problems;
            }

            if (map.Size.x != MasterMap.MapSize || map.Size.z != MasterMap.MapSize)
            {
                problems.Add($"the map is {map.Size.x} by {map.Size.z}, not {MasterMap.MapSize} by {MasterMap.MapSize}");
            }

            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned.ToList();
            if (colonists.Count == 0)
            {
                problems.Add("there are no free colonists on the map");
            }

            CellRect pen = PenRect;
            foreach (Pawn p in colonists)
            {
                if (!p.Drafted)
                {
                    problems.Add($"colonist {DescribePawn(p)} is not drafted");
                }

                if (!pen.Contains(p.Position))
                {
                    problems.Add($"colonist {DescribePawn(p)} is outside the pen {DescribeCell(pen.Min)} to {DescribeCell(pen.Max)}");
                }
            }

            List<Pawn> animals = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).Where(p => p.RaceProps.Animal).ToList();
            if (animals.Count > 0)
            {
                problems.Add($"{animals.Count} colony animal(s) on the map: " + string.Join(", ", animals.Take(5).Select(DescribePawn)));
            }

            List<Pawn> others = map.mapPawns.AllPawnsSpawned.Where(p => p.Faction != Faction.OfPlayer).ToList();
            if (others.Count > 0)
            {
                problems.Add($"{others.Count} non-player pawn(s) on the map: " + string.Join(", ", others.Take(5).Select(DescribePawn)));
            }

            int badCells = 0;
            foreach (IntVec3 c in AreaRect)
            {
                if (!c.InBounds(map))
                {
                    problems.Add($"test area cell {DescribeCell(c)} is outside the map");
                    break;
                }

                List<Thing> things = c.GetThingList(map);
                if (!c.Standable(map) || c.Roofed(map) || c.Fogged(map) || things.Count > 0)
                {
                    problems.Add($"test area cell {DescribeCell(c)}: standable {c.Standable(map)}, roofed {c.Roofed(map)}, fogged {c.Fogged(map)}, things {string.Join("/", things.Select(t => t.def.defName))}");
                    if (++badCells >= 10)
                    {
                        problems.Add("(more bad cells not listed)");
                        break;
                    }
                }
            }

            if (ModsConfig.IdeologyActive && Faction.OfPlayer.ideos?.PrimaryIdeo == null)
            {
                problems.Add("Ideology is active but the colony has no primary ideoligion");
            }

            return problems;
        }

        /// <summary>Main thread. Closes dialogs that block play (the scenario intro and the like),
        /// leaving the test runner's own windows alone.</summary>
        public static void CloseDialogs()
        {
            foreach (Window w in Find.WindowStack.Windows.ToList())
            {
                string ns = w.GetType().Namespace ?? string.Empty;
                if (ns.StartsWith("RimWorks", StringComparison.Ordinal))
                {
                    continue;
                }

                if (w.layer == WindowLayer.Dialog || w is Dialog_NodeTree || w is Dialog_MessageBox)
                {
                    Find.WindowStack.TryRemove(w, false);
                }
            }
        }

        /// <summary>Main thread.</summary>
        public static string DescribeGameState()
        {
            string map;
            try
            {
                map = Current.Game != null && Find.CurrentMap != null ? Find.CurrentMap.Size.ToString() : "none";
            }
            catch (Exception ex)
            {
                map = "unreadable (" + ex.GetType().Name + ")";
            }

            return $"program state {Current.ProgramState}, "
                + $"game {(Current.Game == null ? "none" : "exists, type " + Current.Game.GetType().FullName)}, "
                + $"long event running or waiting {LongEventHandler.AnyEventNowOrWaiting}, "
                + $"should wait for event {LongEventHandler.ShouldWaitForEvent}, "
                + $"{DescribeLongEvents()}, "
                + $"windows [{DescribeWindows()}], "
                + $"current map {map}";
        }

        /// <summary>Main thread. The current long event's text and the queue length, read by
        /// reflection from LongEventHandler's private fields. Never throws.</summary>
        private static string DescribeLongEvents()
        {
            try
            {
                const System.Reflection.BindingFlags Flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
                Type handler = typeof(LongEventHandler);
                object current = handler.GetField("currentEvent", Flags)?.GetValue(null);
                string currentText = "none";
                if (current != null)
                {
                    const System.Reflection.BindingFlags Inst = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
                    Type t = current.GetType();
                    object key = t.GetField("eventTextKey", Inst)?.GetValue(current);
                    object text = t.GetField("eventText", Inst)?.GetValue(current);
                    object toil = t.GetField("levelToLoad", Inst)?.GetValue(current);
                    currentText = $"key \"{key}\", text \"{text}\", level \"{toil}\"";
                }

                int queued = -1;
                if (handler.GetField("eventQueue", Flags)?.GetValue(null) is System.Collections.ICollection queue)
                {
                    queued = queue.Count;
                }

                return $"current long event {currentText}, queued long events {queued}";
            }
            catch (Exception ex)
            {
                return "long event details unavailable (" + ex.GetType().Name + ")";
            }
        }

        /// <summary>Main thread. The window types on the window stack. Never throws.</summary>
        private static string DescribeWindows()
        {
            try
            {
                return string.Join(", ", Find.WindowStack.Windows.Select(w => w.GetType().Name));
            }
            catch (Exception ex)
            {
                return "unavailable (" + ex.GetType().Name + ")";
            }
        }
    }

    /// <summary>What a build returns: the summary for the report and the world seed the built game has.</summary>
    internal sealed class BuildResult
    {
        public string Summary;
        public string Seed;
    }
}
