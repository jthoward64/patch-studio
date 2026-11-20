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
    };

    /// <summary>What a record needs for the keyword to apply; null when any record of its types will do.</summary>
    public static RecordTest? Of(string editorId) => Gates.GetValueOrDefault(editorId);
}
