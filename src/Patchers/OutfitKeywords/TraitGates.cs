// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Keywords that mean something only on some records, and what those records have.</summary>
internal static class TraitGates
{
    // Advanced Nudity Detection reads these only as overriding the body slot's cover-everything default
    private static readonly Dictionary<string, RecordTest> Gates = new(StringComparer.Ordinal)
    {
        ["AND_EffectivelyNaked"] = Rules.InBodySlot,
        ["AND_EffectivelyNaked_Male"] = Rules.InBodySlot,
        ["AND_NearlyNaked"] = Rules.InBodySlot,
        ["AND_NearlyNaked_Male"] = Rules.InBodySlot,

        // SexLab Aroused's main cuirass keywords, one to a piece in the body slot
        ["SLA_ArmorPretty"] = Rules.InBodySlot,
        ["EroticArmor"] = Rules.InBodySlot,
        ["SLA_ArmorSpendex"] = Rules.InBodySlot,
        ["SLA_ArmorLewdLeotard"] = Rules.InBodySlot,
        ["SLA_ArmorCurtain"] = Rules.InBodySlot,
        ["SLA_ArmorHalfNakedBikini"] = Rules.InBodySlot,
        ["SLA_ArmorTransparent"] = Rules.InBodySlot,
        ["SLA_ArmorHalfNaked"] = Rules.InBodySlot,
        ["SLA_ArmorRubber"] = Rules.InBodySlot,
    };

    /// <summary>What a record needs for a keyword coverage measures to apply; null when any record of its types will do.</summary>
    public static RecordTest? Of(string editorId) => Gates.GetValueOrDefault(editorId);

    /// <summary>What a record needs for the keyword to apply; null when any record of its types will do.</summary>
    /// <param name="editorId">The keyword.</param>
    /// <param name="keywords">The catalogue's keywords by editor ID.</param>
    public static RecordTest? Of(string editorId, IReadOnlyDictionary<string, OutfitKeyword> keywords) =>
        ModestyCoverage.Keywords.Contains(editorId) ? Modesty(editorId, keywords) : Of(editorId);

    // a Dynamic Female Modesty keyword only where it changes what the piece counts as covering, and no keyword before it would do the same;
    // and where the record has it, so it can be taken off
    private static RecordTest Modesty(string editorId, IReadOnlyDictionary<string, OutfitKeyword> keywords) => new(Strings.ChangesModesty, record =>
    {
        if (keywords.GetValueOrDefault(editorId)?.Form is { } form && record.Keywords.Contains(form))
        {
            return true;
        }
        if (record.BipedSlots is not { } slots)
        {
            return false;
        }
        var body = ModestyCoverage.Body.Any(record.Keywords.Contains);
        var reads = ModestyCoverage.Of(slots, body, new HashSet<string>(StringComparer.Ordinal) { editorId });
        return reads != ModestyCoverage.Of(slots, body, new HashSet<string>(StringComparer.Ordinal))
            && ModestyCoverage.Keywords.TakeWhile(k => k != editorId).All(k => ModestyCoverage.Of(slots, body, new HashSet<string>(StringComparer.Ordinal) { k }) != reads);
    });
}
