using System;
using System.Collections.Generic;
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
    /// Ground setup for every scenario (no fixture save, owner decision 2026-12-18): a fresh
    /// generated test game, a cleared pen with the starting colonists parked in it drafted, no
    /// colony animals, and a cleared test area.
    ///
    /// The new game uses the game's own dev "quick test" path (Root_Play.SetupForQuickTestPlay, then
    /// PageUtility.InitGameStart), queued as a long event from the main menu, with a fixed random
    /// seed, a temperate forest tile, summer, and a 200 by 200 map. Once it is playing, the
    /// storyteller's incident makers are removed, the game is paused and stays paused.
    /// </summary>
    [PickleSteps]
    public class SetupSteps
    {
        /// <summary>Seed for the world and everything random during setup.</summary>
        private const int WorldSeed = 20261218;

        private const double MenuTimeoutSeconds = 120;
        private const double GenerationTimeoutSeconds = 270;

        /// <summary>Set by the queued long event if the quick-test setup throws.</summary>
        private static volatile string generationError;

        // ====================================================================================
        // A fresh generated test game
        // ====================================================================================

        [Given("a fresh test map of {int} by {int} cells is generated", TimeoutSeconds = 300)]
        public async Task FreshTestMap(PickleContext ctx, int width, int height)
        {
            ctx.Require(width == height, $"the test map must be square; got {width} by {height}");
            ctx.Require(width >= 50 && width <= 400, $"a {width} by {height} map is not a sensible test map size");

            // 1. Leave any running game for the main menu, and wait until nothing is loading.
            bool inGame = await OnMain(() => Current.ProgramState != ProgramState.Entry || Current.Game != null);
            if (inGame)
            {
                await OnMain(() => GenScene.GoToMainMenu());
            }

            bool atMenu = await PollUntil(ctx, () =>
                Current.ProgramState == ProgramState.Entry && Current.Game == null && !LongEventHandler.AnyEventNowOrWaiting,
                MenuTimeoutSeconds);
            ctx.Require(atMenu, "the game did not get back to the main menu in time: " + await OnMain(DescribeGameState));

            // 2. Queue the quick-test setup and the game start, as the dev "quick test" button does.
            generationError = null;
            await OnMain(() =>
            {
                LongEventHandler.QueueLongEvent(() => SetUpTestGame(width), "GeneratingMap", false, null);
            });

            // 3. Wait until the game is playing on a map of the right size, with nothing loading.
            bool playing = await PollUntil(ctx, () =>
            {
                if (generationError != null)
                {
                    return true;
                }

                return Current.ProgramState == ProgramState.Playing
                    && Find.CurrentMap != null
                    && !LongEventHandler.AnyEventNowOrWaiting;
            }, GenerationTimeoutSeconds, framesBetween: 10);

            ctx.Require(generationError == null, "setting up the test game failed: " + generationError);
            ctx.Require(playing, "the test game did not start in time: " + await OnMain(DescribeGameState));

            // Let dialogs queued with ExecuteWhenFinished (the scenario's intro) open, then tidy up.
            await ctx.WaitFrames(10);
            await OnMain(() => QuietTheGame(ctx, width));

            // The starting colonists arrive in drop pods: run the game until they have all landed.
            int ranTicks = await RunUntilColonistsLanded(ctx);

            string summary = await OnMain(() => AfterColonistsLanded(ctx, ranTicks));
            await ctx.WaitFrames(5);
            await OnMain(CloseDialogs);
            ctx.Attach("test-game", summary);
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
        private static void SetUpTestGame(int mapSize)
        {
            try
            {
                Rand.PushState(WorldSeed);
                try
                {
                    Root_Play.SetupForQuickTestPlay();
                    Find.GameInitData.mapSize = mapSize;
                    Find.GameInitData.startingSeason = Season.Summer;
                    PlanetTile tile = FindTestTile();
                    if (tile.Valid)
                    {
                        Find.GameInitData.startingTile = tile;
                    }
                }
                finally
                {
                    Rand.PopState();
                }

                PageUtility.InitGameStart();
            }
            catch (Exception ex)
            {
                generationError = ex.ToString();
                Log.Error($"{LogPrefix}setting up the test game failed: {ex}");
            }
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

                if (info.hilliness != Hilliness.Flat && info.hilliness != Hilliness.SmallHills)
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

        /// <summary>Checks the map size, pauses the game, removes the storyteller's incident makers
        /// and closes the start dialogs.</summary>
        private static void QuietTheGame(PickleContext ctx, int size)
        {
            Map map = Find.CurrentMap;
            ctx.Require(map.Size.x == size && map.Size.z == size, $"the map is {map.Size.x} by {map.Size.z}, not {size} by {size}");

            Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;

            // No incidents: without its comps the storyteller fires nothing.
            Find.Storyteller.storytellerComps.Clear();
            Find.Storyteller.incidentQueue.Clear();

            CloseDialogs();
        }

        /// <summary>Keeps the game paused, removes every pawn not of the colony, and checks the
        /// colony has what the tests need. Returns a summary.</summary>
        private static string AfterColonistsLanded(PickleContext ctx, int ranTicks)
        {
            Map map = Find.CurrentMap;
            Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
            ctx.Require(!map.listerThings.AllThings.Any(IsArrivalVehicle), $"the starting colonists were still arriving after {ranTicks} ticks");

            int removed = 0;
            foreach (Pawn p in map.mapPawns.AllPawnsSpawned.ToList())
            {
                if (p.Faction != Faction.OfPlayer)
                {
                    p.Destroy(DestroyMode.Vanish);
                    removed++;
                }
            }

            ctx.Require(map.mapPawns.FreeColonistsSpawnedCount >= 1, "the test colony has no free colonists");
            if (ModsConfig.IdeologyActive)
            {
                ctx.Require(Faction.OfPlayer.ideos?.PrimaryIdeo != null, "Ideology is active but the test colony has no primary ideoligion");
            }

            Tile tile = Find.WorldGrid[map.Tile];
            string summary = $"seed \"{Find.World.info.seedString}\", tile {map.Tile}, biome {tile.PrimaryBiome?.defName}, "
                + $"hilliness {tile.hilliness}, map {map.Size.x} by {map.Size.z}, "
                + $"{map.mapPawns.FreeColonistsSpawnedCount} colonist(s), {removed} other pawn(s) removed, "
                + $"ran {ranTicks} ticks for the landing, tick {Find.TickManager.TicksGame}";
            Log.Message(LogPrefix + "test game ready: " + summary);
            return summary;
        }

        /// <summary>Closes dialogs that block play (the scenario intro and the like), leaving the
        /// test runner's own windows alone.</summary>
        private static void CloseDialogs()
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

        private static string DescribeGameState()
        {
            return $"program state {Current.ProgramState}, game {(Current.Game == null ? "none" : "exists")}, "
                + $"long event running or waiting {LongEventHandler.AnyEventNowOrWaiting}, "
                + $"current map {(Current.Game != null && Find.CurrentMap != null ? Find.CurrentMap.Size.ToString() : "none")}";
        }

        // ====================================================================================
        // Clearing an area
        // ====================================================================================

        [Given("the area from \\({int}, {int}\\) to \\({int}, {int}\\) is cleared", TimeoutSeconds = 120)]
        public Task ClearArea(PickleContext ctx, int x1, int z1, int x2, int z2)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                CellRect rect = RequireRect(ctx, map, x1, z1, x2, z2);

                // A colonist inside would be destroyed with everything else: that's broken setup.
                foreach (Pawn p in map.mapPawns.FreeColonistsSpawned)
                {
                    ctx.Require(!rect.Contains(p.Position), $"colonist {DescribePawn(p)} is inside the area to clear");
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
                            if (!seen.Add(t) || t.Destroyed || !t.Spawned)
                            {
                                continue;
                            }

                            if (t is Pawn p && p.IsFreeColonist)
                            {
                                ctx.Require(false, $"colonist {DescribePawn(p)} appeared inside the area while clearing it");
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
                            map.terrainGrid.SetTerrain(c, TerrainDefOf.Soil);
                            map.roofGrid.SetRoof(c, null);
                            map.fogGrid.Unfog(c);
                        }
                    }

                    if (seen.Count == 0)
                    {
                        break;
                    }
                }

                var problems = new List<string>();
                foreach (IntVec3 c in rect)
                {
                    if (!c.Standable(map) || c.Roofed(map) || c.Fogged(map) || c.GetThingList(map).Count > 0)
                    {
                        problems.Add($"{DescribeCell(c)}: standable {c.Standable(map)}, roofed {c.Roofed(map)}, fogged {c.Fogged(map)}, things {string.Join("/", c.GetThingList(map).Select(t => t.def.defName))}");
                        if (problems.Count >= 10)
                        {
                            break;
                        }
                    }
                }

                ctx.Require(problems.Count == 0, $"the area {DescribeCell(rect.Min)} to {DescribeCell(rect.Max)} is not clear after clearing:\n" + string.Join("\n", problems));
                Log.Message($"{LogPrefix}cleared {DescribeCell(rect.Min)} to {DescribeCell(rect.Max)}: {things} thing(s) removed");
            });
        }

        // ====================================================================================
        // Parking the starting colonists
        // ====================================================================================

        [Given("the starting colonists wait drafted in the area from \\({int}, {int}\\) to \\({int}, {int}\\)", TimeoutSeconds = 30)]
        public Task ParkColonists(PickleContext ctx, int x1, int z1, int x2, int z2)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                CellRect rect = RequireRect(ctx, map, x1, z1, x2, z2);
                List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned.ToList();
                var cells = rect.Cells.Where(c => c.Standable(map) && c.GetFirstPawn(map) == null).ToList();
                ctx.Require(cells.Count >= colonists.Count, $"the pen has {cells.Count} free standable cell(s) for {colonists.Count} colonist(s)");

                for (int i = 0; i < colonists.Count; i++)
                {
                    Pawn p = colonists[i];
                    ctx.Require(p.drafter != null, $"starting colonist {DescribePawn(p)} can't be drafted");
                    p.jobs?.StopAll();
                    p.pather?.StopDead();
                    p.Position = cells[i];
                    p.Notify_Teleported(true, true);
                    p.drafter.Drafted = true;
                    ctx.Require(p.Drafted, $"starting colonist {DescribePawn(p)} did not stay drafted");
                }

                Log.Message($"{LogPrefix}parked {colonists.Count} starting colonist(s) drafted in {DescribeCell(rect.Min)} to {DescribeCell(rect.Max)}");
            });
        }

        // ====================================================================================
        // No colony animals
        // ====================================================================================

        [Given("the colony has no animals of its own")]
        public Task NoColonyAnimals(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Map map = RequireMap(ctx);
                List<Pawn> animals = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).Where(p => p.RaceProps.Animal).ToList();
                foreach (Pawn p in animals)
                {
                    p.Destroy(DestroyMode.Vanish);
                }

                Log.Message($"{LogPrefix}removed {animals.Count} colony animal(s)");
            });
        }

        // ====================================================================================
        // Helpers
        // ====================================================================================

        private static CellRect RequireRect(PickleContext ctx, Map map, int x1, int z1, int x2, int z2)
        {
            IntVec3 a = RequireCell(ctx, map, x1, z1);
            IntVec3 b = RequireCell(ctx, map, x2, z2);
            return CellRect.FromLimits(a, b);
        }
    }
}
