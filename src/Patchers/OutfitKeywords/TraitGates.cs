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

    /// <summary>What a record needs for a keyword mesh shape measures to apply; null when any record of its types will do.</summary>
    public static RecordTest? Of(string editorId) => Gates.GetValueOrDefault(editorId);

    /// <summary>What a record needs for the keyword to apply; null when any record of its types will do.</summary>
    /// <param name="editorId">The keyword.</param>
    /// <param name="keywords">The catalogue's keywords by editor ID.</param>
    public static RecordTest? Of(string editorId, IReadOnlyDictionary<string, OutfitKeyword> keywords) =>
        ModestyCoverage.Keywords.Contains(editorId) ? Modesty(editorId, keywords) : Of(editorId);

    // a Dynamic Female Modesty keyword only where it changes what the piece counts as covering, and no keyword before it would do the same;
    // and where the record has it, so it can be taken off
    private static RecordTest Modesty(string editorId, IReadOnlyDictionary<string, OutfitKeyword> keywords)
    {
        var form = keywords.GetValueOrDefault(editorId)?.Form;
        var alone = Alone[editorId];
        IReadOnlySet<string>[] earlier = [.. ModestyCoverage.Keywords.TakeWhile(k => k != editorId).Select(k => Alone[k])];
        return new(Strings.ChangesModesty, record =>
        {
            if (form is { } own && record.Keywords.Contains(own))
            {
                return true;
            }
            if (record.BipedSlots is not { } slots)
            {
                return false;
            }
            var body = false;
            foreach (var keyword in ModestyCoverage.Body)
            {
                body |= record.Keywords.Contains(keyword);
            }
            var reads = ModestyCoverage.Of(slots, body, alone);
            if (reads == ModestyCoverage.Of(slots, body, None))
            {
                return false;
            }
            foreach (var before in earlier)
            {
                if (ModestyCoverage.Of(slots, body, before) == reads)
                {
                    return false;
                }
            }
            return true;
        });
    }

    private static readonly IReadOnlySet<string> None = new HashSet<string>(StringComparer.Ordinal);

    // each of its keywords on its own
    private static readonly Dictionary<string, IReadOnlySet<string>> Alone =
        ModestyCoverage.Keywords.ToDictionary(k => k, k => (IReadOnlySet<string>)new HashSet<string>(StringComparer.Ordinal) { k }, StringComparer.Ordinal);
}
