// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.Json;

namespace PatchStudio.Core.GameSetup;

public sealed partial record DataSource
{
    private const string AmethystConfigName = "AmethystModManager";
    private const string AmethystFlatpakId = "io.github.Amethyst.ModManager";

    /// <param name="stagingDirectory">Amethyst's staging folder for the game, named after the game.</param>
    /// <param name="profileName">The profile to read.</param>
    /// <param name="configDirectory">Amethyst's config folder; found in the usual places when null.</param>
    public static DataSource FromAmethyst(string stagingDirectory, string profileName, string? configDirectory = null)
    {
        var gameName = Path.GetFileName(Path.TrimEndingDirectorySeparator(stagingDirectory));
        var profile = Path.Combine(stagingDirectory, "profiles", profileName);
        var state = AmethystProfileState.Load(Path.Combine(profile, "profile_state.json"));
        var gameConfig = (configDirectory ?? FindAmethystConfig(gameName)) is { } config ? Path.Combine(config, "games", gameName) : null;
        using var paths = gameConfig is not null && File.Exists(Path.Combine(gameConfig, "paths.json"))
            ? JsonDocument.Parse(File.ReadAllText(Path.Combine(gameConfig, "paths.json")))
            : null;
        string? Setting(string name) =>
            paths?.RootElement.TryGetProperty(name, out var value) == true && value.GetString() is { Length: > 0 } text ? text : null;

        var gamePath = state.GamePath ?? Setting("game_path")
            ?? throw new InvalidDataException($"No game path for Amethyst profile {profileName}");
        var mods = state.ProfileSpecificMods ? Path.Combine(profile, "mods") : Path.Combine(stagingDirectory, "mods");
        return FromModManager(
            gamePath,
            mods,
            Path.Combine(profile, "modlist.txt"),
            Path.Combine(Path.GetDirectoryName(mods)!, "overwrite"),
            Path.Combine(profile, Setting("plugins_txt_filename") ?? "plugins.txt"),
            new AmethystRules(state, AmethystRouting.Load(gameName, gameConfig)));
    }

    private static string? FindAmethystConfig(string gameName)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string?[] candidates =
        [
            Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } xdg ? Path.Combine(xdg, AmethystConfigName) : null,
            Path.Combine(home, ".config", AmethystConfigName),
            Path.Combine(home, ".var", "app", AmethystFlatpakId, "config", AmethystConfigName),
        ];
        return candidates.FirstOrDefault(c => c is not null && Directory.Exists(Path.Combine(c, "games", gameName)));
    }

    private sealed class AmethystRules(AmethystProfileState state, AmethystRouting routing) : IModManagerRules
    {
        public IDataPathMap OverwriteMap { get; } = new AmethystModMap(new AmethystModFiles(), routing);

        public bool IgnoresFolder(string folderName) => false;

        public ModMetadata Metadata(string modName, string modRoot)
        {
            var metadata = ModMetadata.Read(modName, modRoot);
            return metadata with
            {
                NexusId = metadata.NexusId ?? state.NexusIds.GetValueOrDefault(modName),
                Notes = metadata.Notes ?? state.Notes.GetValueOrDefault(modName),
            };
        }

        public IDataPathMap ModMap(string modName) =>
            new AmethystModMap(state.Files.GetValueOrDefault(modName) ?? new AmethystModFiles(), routing);
    }

    private sealed class AmethystModMap(AmethystModFiles files, AmethystRouting routing) : IDataPathMap
    {
        private const string DataPrefix = "data/";

        // filegraph/paths.py EXCLUDE_NAMES
        private static readonly HashSet<string> ExcludedNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "meta.ini", ".mm_overwrite_log.txt", ".mm_merge_inventory.xml", "vortex_override_instructions.json", ".amethyst_vortex_sources.json",
        };

        public bool FollowsLinks => false;

        // filegraph/adapter.py _scan_root, with the default filemap_exclude_dirs
        public bool EntersDirectory(string layerPath)
        {
            var name = Name(layerPath);
            return !name.Equals("fomod", StringComparison.OrdinalIgnoreCase)
                && !name.StartsWith("prefix_", StringComparison.Ordinal)
                && name != ".mm_bundle"
                && !IsMacJunk(name);
        }

        public string? ToDataPath(string layerPath)
        {
            var name = Name(layerPath);
            if (ExcludedNames.Contains(name) || IsMacJunk(name)
                || files.Excluded.Contains(layerPath) || files.Root.Contains(layerPath) || ManagerFiles.Contains(layerPath))
            {
                return null;
            }
            var (claimed, destination) = routing.Route(layerPath);
            if (claimed)
            {
                return destination is not null && destination.StartsWith(DataPrefix, StringComparison.OrdinalIgnoreCase)
                    ? destination[DataPrefix.Length..]
                    : null;
            }
            var slash = layerPath.IndexOf('/', StringComparison.Ordinal);
            return slash > 0 && files.StripPrefixes.Contains(layerPath[..slash]) ? layerPath[(slash + 1)..] : layerPath;
        }

        private static string Name(string layerPath) => layerPath[(layerPath.LastIndexOf('/') + 1)..];

        private static bool IsMacJunk(string name) => name.StartsWith("._", StringComparison.Ordinal) || name is ".DS_Store" or "__MACOSX";
    }

    /// <summary>A mod's per-file settings, keyed by path within the mod; Amethyst stores them lowercased.</summary>
    private sealed class AmethystModFiles
    {
        public HashSet<string> Excluded { get; } = new(StringComparer.OrdinalIgnoreCase);

        public HashSet<string> Root { get; } = new(StringComparer.OrdinalIgnoreCase);

        public HashSet<string> StripPrefixes { get; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private sealed class AmethystProfileState
    {
        public string? GamePath { get; private init; }

        public bool ProfileSpecificMods { get; private init; }

        public Dictionary<string, AmethystModFiles> Files { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, int?> NexusIds { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, string?> Notes { get; } = new(StringComparer.Ordinal);

        public static AmethystProfileState Load(string path)
        {
            if (!File.Exists(path))
            {
                return new AmethystProfileState();
            }
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var root = document.RootElement;
            var settings = Object(root, "profile_settings");
            var state = new AmethystProfileState
            {
                GamePath = settings?.TryGetProperty("game_path", out var game) == true && game.GetString() is { Length: > 0 } g ? g : null,
                ProfileSpecificMods = settings?.TryGetProperty("profile_specific_mods", out var specific) == true
                    && specific.ValueKind == JsonValueKind.True,
            };
            state.ReadFiles(root, "excluded_mod_files", files => files.Excluded);
            state.ReadFiles(root, "root_mod_files", files => files.Root);
            state.ReadFiles(root, "mod_strip_prefixes", files => files.StripPrefixes);
            foreach (var (mod, identity) in Entries(root, "group_identity_map"))
            {
                // nexus:<id>:<name>
                if (identity.GetString()?.Split(':') is ["nexus", var id, ..]
                    && int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var nexusId) && nexusId > 0)
                {
                    state.NexusIds[mod] = nexusId;
                }
            }
            foreach (var (mod, note) in Entries(root, "mod_notes"))
            {
                if (note.GetString() is { } text && !string.IsNullOrWhiteSpace(text))
                {
                    state.Notes[mod] = text;
                }
            }
            return state;
        }

        private void ReadFiles(JsonElement root, string key, Func<AmethystModFiles, HashSet<string>> set)
        {
            foreach (var (mod, paths) in Entries(root, key))
            {
                if (paths.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }
                if (!Files.TryGetValue(mod, out var files))
                {
                    Files[mod] = files = new AmethystModFiles();
                }
                foreach (var path in paths.EnumerateArray())
                {
                    if (path.GetString() is { Length: > 0 } text)
                    {
                        set(files).Add(text.Replace('\\', '/').Trim('/'));
                    }
                }
            }
        }

        private static JsonElement? Object(JsonElement root, string key) =>
            root.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Object ? value : null;

        private static IEnumerable<(string Name, JsonElement Value)> Entries(JsonElement root, string key) =>
            Object(root, key) is { } map ? map.EnumerateObject().Select(p => (p.Name, p.Value)) : [];
    }
}
