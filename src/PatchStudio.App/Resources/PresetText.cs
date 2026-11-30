// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Resources;

/// <summary>What the shipped presets, their groups and states are called, by their IDs.</summary>
internal static class PresetText
{
    public static string Group(string id) => Lookup("PresetGroup", id);

    public static string State(string id) => Lookup("PresetState", id);

    public static string Preset(string id) => Lookup("Preset", id);

    /// <returns>The keys of the text a catalogue's groups, states and presets are read by.</returns>
    public static IEnumerable<string> Keys(Core.Presets.PresetCatalog catalog) =>
    [
        .. catalog.Groups.Select(g => Key("PresetGroup", g.Id)),
        .. catalog.Groups.SelectMany(g => g.States).Select(s => Key("PresetState", s.Id)),
        .. catalog.Presets.Select(p => Key("Preset", p.Id)),
    ];

    // an ID without text of its own reads as itself
    private static string Lookup(string prefix, string id) => Strings.ResourceManager.GetString(Key(prefix, id), Strings.Culture) ?? id;

    private static string Key(string prefix, string id) => prefix + char.ToUpperInvariant(id[0]) + id[1..];
}
