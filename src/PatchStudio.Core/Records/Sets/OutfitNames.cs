// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Records.Sets;

/// <summary>The editor IDs proposed for outfits made from proposals.</summary>
public static class OutfitNames
{
    /// <summary>The prefix, the words the pieces' editor IDs share but piece words, <c>Outfit</c> and the variant: <c>ElvenOutfitNoHelmet</c>.</summary>
    /// <param name="prefix">The project's outfit prefix; empty for none.</param>
    /// <param name="pieces">The complete outfit's pieces' editor IDs, the seed's first, whose word order the name keeps.</param>
    /// <param name="lighter">The lighter variant; null for the complete outfit.</param>
    public static string Of(string prefix, IReadOnlyList<string?> pieces, LighterOutfit? lighter)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        var words = pieces.Select(p => SetWords.Words(p).ToHashSet(StringComparer.Ordinal)).ToList();
        var stem = SetWords.Parts(pieces is [var first, ..] ? first : null)
            .Where(w => !SetWords.Piece(w) && words.All(p => p.Contains(w.ToUpperInvariant())))
            .Select(w => char.ToUpperInvariant(w[0]) + w[1..]);
        return prefix + string.Concat(stem) + "Outfit" + lighter switch
        {
            LighterOutfit.WithoutHead => "NoHelmet",
            LighterOutfit.WithoutHeadAndArms => "NoHelmetGloves",
            _ => "",
        };
    }
}
