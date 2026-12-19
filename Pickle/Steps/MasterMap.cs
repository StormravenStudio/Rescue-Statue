using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace RescueStatue.Steps
{
    /// <summary>
    /// The definition of the master test map (owner decision 2026-12-18 21:11): every value the master
    /// test save is built from, and nothing else decides them. The build routine (<see cref="MasterBuild"/>)
    /// reads its values from here, and <see cref="Fingerprint"/> is the SHA-256 of <see cref="CanonicalText"/>.
    ///
    /// Bump <see cref="DefinitionVersion"/> whenever the build code changes in a way these values don't
    /// show: the fingerprint changes with it and the master is rebuilt on the next run.
    ///
    /// Game version and mod list are not in the fingerprint; the up-to-date step compares them with the
    /// stamp separately (a save from another game version or mod list can't load cleanly).
    ///
    /// Pure data and file helpers: nothing here touches the game, so it is safe on any thread.
    /// </summary>
    internal static class MasterMap
    {
        /// <summary>The fixture name; the file is Pickle/Fixtures/&lt;Name&gt;.rws.</summary>
        public const string Name = "rescue-statue-base";

        /// <summary>Bump when the build code changes in a way the values below don't show.</summary>
        /// <remarks>2: the build now really generates the world from <see cref="WorldSeed"/> (it got a
        /// random seed before), checks the built world's seed and stamps it.
        /// 3: the pen and test area are cleared to Concrete (fertility 0) instead of Soil, so plants
        /// can't grow into them.</remarks>
        public const int DefinitionVersion = 3;

        /// <summary>This mod's package ID, to find its folder (and so Pickle/Fixtures/).</summary>
        public const string PackageId = "daraynlb.rescuestatue";

        public const int WorldSeed = 20261218;

        /// <summary>The world's seed string as the game keeps it (World.info.seedString). The build
        /// generates the world with exactly this and fails if the built world has any other.</summary>
        public static string WorldSeedString => WorldSeed.ToString(CultureInfo.InvariantCulture);

        public const int MapSize = 200;
        public const string Biome = "TemperateForest";
        public const string Hilliness = "Flat|SmallHills";
        public const string TileRule = "first surface tile in index order with the biome and hilliness above that allows a new settlement";
        public const string Season = "Summer";
        public const string Start = "Root_Play.SetupForQuickTestPlay (Crashlanded) with the world seed string above, PageUtility.InitGameStart, run until the drop pods have landed";
        public const string Storyteller = "no incidents (storyteller comps and incident queue cleared)";

        public const int PenMinX = 10, PenMinZ = 10, PenMaxX = 30, PenMaxZ = 30;
        public const int AreaMinX = 70, AreaMinZ = 80, AreaMaxX = 170, AreaMaxZ = 120;
        public const string AreaTerrain = "Concrete";

        /// <summary>Name of the game's own save the build writes before copying it into the fixtures folder.</summary>
        public const string BuildSaveName = "RescueStatueTests-master-build";

        /// <summary>Name of the temporary copy in the save list for the once-per-run trial load.</summary>
        public const string TrialSaveName = "RescueStatueTests-master-trial";

        /// <summary>Prefix of every save a scenario writes for itself (save and reload).</summary>
        public const string ScenarioSavePrefix = "RescueStatueTests-";

        public const string RwsExtension = ".rws";

        /// <summary>
        /// One key=value per line, fixed order, invariant culture. This is what the fingerprint hashes,
        /// and the stamp keeps a readable copy of it.
        /// </summary>
        public static string CanonicalText
        {
            get
            {
                var lines = new List<KeyValuePair<string, string>>
                {
                    Pair("name", Name),
                    Pair("definitionVersion", DefinitionVersion),
                    Pair("worldSeed", WorldSeed),
                    Pair("mapSize", $"{MapSize}x{MapSize}"),
                    Pair("biome", Biome),
                    Pair("hilliness", Hilliness),
                    Pair("tile", TileRule),
                    Pair("season", Season),
                    Pair("start", Start),
                    Pair("storyteller", Storyteller),
                    Pair("pen", $"({PenMinX},{PenMinZ})-({PenMaxX},{PenMaxZ}) cleared to {AreaTerrain}, unroofed, unfogged"),
                    Pair("colonists", "every starting colonist drafted in the pen, one per cell"),
                    Pair("colonyAnimals", "none"),
                    Pair("nonPlayerPawns", "none"),
                    Pair("testArea", $"({AreaMinX},{AreaMinZ})-({AreaMaxX},{AreaMaxZ}) cleared to {AreaTerrain}, unroofed, unfogged, empty"),
                    Pair("statue", "not in the master; each scenario places it"),
                    Pair("paused", "true"),
                };

                var sb = new StringBuilder();
                foreach (KeyValuePair<string, string> line in lines)
                {
                    sb.Append(line.Key).Append('=').Append(line.Value).Append('\n');
                }

                return sb.ToString();
            }
        }

        /// <summary>SHA-256 of <see cref="CanonicalText"/> (UTF-8), lower-case hex.</summary>
        public static string Fingerprint => Sha256Hex(Encoding.UTF8.GetBytes(CanonicalText));

        private static KeyValuePair<string, string> Pair(string key, string value) => new KeyValuePair<string, string>(key, value);

        private static KeyValuePair<string, string> Pair(string key, int value) => new KeyValuePair<string, string>(key, value.ToString(CultureInfo.InvariantCulture));

        // ====================================================================================
        // Hashing
        // ====================================================================================

        public static string Sha256Hex(byte[] data)
        {
            byte[] hash = SHA256.HashData(data);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        /// <summary>SHA-256 of a file's bytes, lower-case hex.</summary>
        public static string FileSha256(string path)
        {
            using FileStream stream = File.OpenRead(path);
            byte[] hash = SHA256.HashData(stream);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        // ====================================================================================
        // Paths
        // ====================================================================================

        public static string RwsPath(string fixturesDir) => Path.Combine(fixturesDir, Name + RwsExtension);

        public static string TmpPath(string fixturesDir) => Path.Combine(fixturesDir, Name + RwsExtension + ".tmp");

        public static string StampPath(string fixturesDir) => Path.Combine(fixturesDir, Name + ".fingerprint.txt");

        /// <summary>True when <paramref name="path"/> is <paramref name="dir"/> or anywhere inside it.</summary>
        public static bool IsUnder(string path, string dir)
        {
            string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string root = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return full.Equals(root, StringComparison.OrdinalIgnoreCase)
                || full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                || full.StartsWith(root + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// The stamp next to the master save, written last in a build: the definition fingerprint, the
    /// SHA-256 of the .rws as written, the game version and the active mods in load order, then the
    /// definition's canonical text for people to read.
    /// </summary>
    internal sealed class MasterStamp
    {
        private const string DefinitionHeader = "--- definition (canonical text, what the fingerprint hashes) ---";

        public string Fingerprint;
        public string RwsSha256;
        public string GameVersion;
        public List<string> Mods = new List<string>();
        public string BuiltUtc;

        /// <summary>The world seed string the built game actually has (checked to equal the definition's).</summary>
        public string Seed;

        public static MasterStamp Read(string path)
        {
            var stamp = new MasterStamp();
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.TrimEnd('\r');
                if (line == DefinitionHeader)
                {
                    break;
                }

                if (line.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    continue;
                }

                string key = line.Substring(0, eq);
                string value = line.Substring(eq + 1);
                switch (key)
                {
                    case "fingerprint": stamp.Fingerprint = value; break;
                    case "rwsSha256": stamp.RwsSha256 = value; break;
                    case "gameVersion": stamp.GameVersion = value; break;
                    case "mods": stamp.Mods = value.Length == 0 ? new List<string>() : value.Split(';').ToList(); break;
                    case "builtUtc": stamp.BuiltUtc = value; break;
                    case "seed": stamp.Seed = value; break;
                }
            }

            return stamp;
        }

        public void Write(string path)
        {
            var sb = new StringBuilder();
            sb.Append("# Rescue Statue master test save stamp. Written by the test steps after each build; do not edit.\n");
            sb.Append("fingerprint=").Append(Fingerprint).Append('\n');
            sb.Append("rwsSha256=").Append(RwsSha256).Append('\n');
            sb.Append("gameVersion=").Append(GameVersion).Append('\n');
            sb.Append("mods=").Append(string.Join(";", Mods)).Append('\n');
            sb.Append("builtUtc=").Append(BuiltUtc).Append('\n');
            sb.Append("seed=").Append(Seed).Append('\n');
            sb.Append(DefinitionHeader).Append('\n');
            sb.Append(MasterMap.CanonicalText);
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }
    }
}
