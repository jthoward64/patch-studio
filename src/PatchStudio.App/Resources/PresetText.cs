// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Resources;

/// <summary>What the facts about outfits, their states and the shipped presets are called, by their IDs.</summary>
internal static class PresetText
{
    public static string Fact(string id) => Lookup("PresetGroup", id);

    public static string State(string id) => Lookup("PresetState", id);

    public static string Preset(string id) => Lookup("Preset", id);

    /// <returns>The keys of the text the facts, their states and a catalogue's presets are read by.</returns>
    public static IEnumerable<string> Keys(Core.Presets.PresetCatalog catalog) =>
    [
        .. Contract.Facts.OutfitFacts.All.Select(f => Key("PresetGroup", f.Id)),
        .. Contract.Facts.OutfitFacts.All.SelectMany(f => f.States).Distinct().Select(s => Key("PresetState", s)),
        .. catalog.Presets.Select(p => Key("Preset", p.Id)),
    ];

    // an ID without text of its own reads as itself
    private static string Lookup(string prefix, string id) => Strings.ResourceManager.GetString(Key(prefix, id), Strings.Culture) ?? id;

    private static string Key(string prefix, string id) => prefix + char.ToUpperInvariant(id[0]) + id[1..];
}
