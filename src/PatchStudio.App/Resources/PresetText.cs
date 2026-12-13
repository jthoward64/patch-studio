// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Resources;

/// <summary>What the facts about outfits, their states and the shipped presets are called, by their IDs.</summary>
internal static class PresetText
{
    public static string Fact(string id) => Lookup("PresetGroup", id);

    public static string State(string id) => Lookup("PresetState", id);

    public static string Preset(string id) => Lookup("Preset", id);

    /// <returns>What a state of a fact means, said for that fact where it differs; null for no text.</returns>
    public static string? StateTip(string fact, string state) =>
        TipKeys(fact, state).Select(k => Strings.ResourceManager.GetString(k, Strings.Culture)).FirstOrDefault(t => t is not null);

    /// <returns>The keys of the text the facts, their states and a catalogue's presets are read by.</returns>
    public static IEnumerable<string> Keys(Core.Presets.PresetCatalog catalog) =>
    [
        .. Contract.Facts.OutfitFacts.All.Select(f => Key("PresetGroup", f.Id)),
        .. Contract.Facts.OutfitFacts.All.SelectMany(f => f.States).Distinct().Select(s => Key("PresetState", s)),
        .. catalog.Presets.Select(p => Key("Preset", p.Id)),
        .. Contract.Facts.OutfitFacts.All.SelectMany(f => f.States.SelectMany(s => TipKeys(f.Id, s))),
    ];

    // a state's meaning for one fact first, then for any
    // every see-through fact shares its grades' text
    private static string[] TipKeys(string fact, string state) =>
    [
        Key("PresetStateTip", fact + Key("", state)),
        .. fact.EndsWith("Sheer", StringComparison.Ordinal) ? [Key("PresetStateTipSheer", state)] : Array.Empty<string>(),
        Key("PresetStateTip", state),
    ];

    // an ID without text of its own reads as itself
    private static string Lookup(string prefix, string id) => Strings.ResourceManager.GetString(Key(prefix, id), Strings.Culture) ?? id;

    private static string Key(string prefix, string id) => prefix + char.ToUpperInvariant(id[0]) + id[1..];
}
