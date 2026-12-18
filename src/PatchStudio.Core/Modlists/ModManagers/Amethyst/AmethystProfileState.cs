// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.Json;

namespace PatchStudio.Core.Modlists.ModManagers.Amethyst;

/// <summary>A profile's <c>profile_state.json</c>.</summary>
internal sealed class AmethystProfileState
{
    public string? GamePath { get; private init; }

    public string? PrefixPath { get; private init; }

    public bool? PrefixPathCleared { get; private init; }

    public bool ProfileSpecificMods { get; private init; }

    public bool? ProfileIniFiles { get; private init; }

    public Dictionary<string, AmethystModFiles> Files { get; } = [with(StringComparer.Ordinal)];

    public Dictionary<string, int> NexusIds { get; } = [with(StringComparer.Ordinal)];

    /// <summary>The programs added to the profile, as paths on this host.</summary>
    public IReadOnlyList<string> Executables { get; private init; } = [];

    public static AmethystProfileState Load(string path)
    {
        using var document = JsonElements.ParseFile(path);
        if (document is null)
        {
            return new AmethystProfileState();
        }
        var root = document.RootElement;
        var settings = root.Object("profile_settings");
        var state = new AmethystProfileState
        {
            GamePath = settings?.Text("game_path"),
            PrefixPath = settings?.Text("prefix_path"),
            PrefixPathCleared = settings?.Flag("prefix_path_cleared"),
            ProfileSpecificMods = settings?.Flag("profile_specific_mods") ?? false,
            ProfileIniFiles = settings?.Flag("profile_ini_files"),
            Executables = root.TryGetProperty("custom_exes", out var exes) ? [.. exes.Strings()] : [],
        };
        state.ReadFiles(root, "excluded_mod_files", files => files.Excluded);
        state.ReadFiles(root, "root_mod_files", files => files.Root);
        state.ReadFiles(root, "mod_strip_prefixes", files => files.StripPrefixes);
        foreach (var entry in root.Entries("group_identity_map"))
        {
            if (NexusId(entry.Value) is { } id)
            {
                state.NexusIds[entry.Name] = id;
            }
        }
        return state;
    }

    // nexus:<id>:<name>
    private static int? NexusId(JsonElement identity) =>
        identity.ValueKind == JsonValueKind.String
        && identity.GetString()?.Split(':') is ["nexus", var id, ..]
        && int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var nexusId) && nexusId > 0
            ? nexusId
            : null;

    private void ReadFiles(JsonElement root, string key, Func<AmethystModFiles, HashSet<string>> set)
    {
        foreach (var entry in root.Entries(key))
        {
            if (!Files.TryGetValue(entry.Name, out var files))
            {
                Files[entry.Name] = files = new AmethystModFiles();
            }
            set(files).UnionWith(entry.Value.Strings().Select(DataPath.Normalize));
        }
    }
}
