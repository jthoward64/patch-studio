// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>An apparel item's FIS tag from its biped slots, armor rating and the type and set keywords Fallout 4 gives it.</summary>
internal static class FisArmorRules
{
    private const int FaceGen = 32;
    private const int Body = 33;
    private const int Neck = 50;
    private const int Ring = 51;
    private static readonly int[] Hands = [34, 35];
    private static readonly int[] Face = [47, 48, 49];
    private static readonly int[] Head = [30, 31, 46, 47, 48, 49, 50, 52];
    private static readonly int[] Mouth = [48, 49, 50];

    // [A] torso, arms and legs
    private static readonly (int Slot, string Piece, string PowerPiece, string PackPiece)[] Pieces =
    [
        (41, "Torso", "PowerTorso", "PATORSO"),
        (42, "ArmL", "PowerArmL", "PAARML"),
        (43, "ArmR", "PowerArmR", "PAARMR"),
        (44, "LegL", "PowerLegL", "PALEGL"),
        (45, "LegR", "PowerLegR", "PALEGR"),
    ];

    private static readonly (string Keyword, string Tag)[] Sets =
    [
        ("dn_armor_Metal", "SetMetal"),
        ("dn_armor_Combat", "SetCombat"),
        ("dn_armor_Leather", "SetLeather"),
        ("dn_armor_Synth", "SetSynth"),
        ("dn_armor_Raider", "SetRaider"),
    ];

    /// <summary>Every tag an apparel item can be guessed.</summary>
    public static IEnumerable<string> Tags =>
    [
        .. Pieces.SelectMany(p => new[] { p.Piece, p.PowerPiece, p.PackPiece }), "PowerHelm", "PAHELMET", "PowerArmor",
        .. Sets.Select(s => s.Tag), "VaultSuit", "Ring", "Neck", "Gloves", "Eyes", "Mask", "Hat", "FullHelm", "Helm", "Armor",
        "FullArmor", "FullOutfit", "Clothes",
    ];

    /// <param name="slots">The item's biped slots, by number from 30.</param>
    /// <param name="keywords">The editor IDs of its keywords.</param>
    /// <param name="rating">Its armor rating.</param>
    public static FisGuessHit? For(IReadOnlySet<int> slots, IReadOnlySet<string> keywords, double rating)
    {
        if (slots.Count == 0 || slots.Contains(FaceGen))
        {
            return null;
        }
        if (keywords.Contains("ArmorTypePower"))
        {
            var piece = Pieces.FirstOrDefault(p => slots.Contains(p.Slot));
            string[] tags = piece.Piece is not null ? [piece.PowerPiece, piece.PackPiece, "PowerArmor"]
                : slots.Overlaps(Head) ? ["PowerHelm", "PAHELMET", "PowerArmor"]
                : ["PowerArmor"];
            return new FisGuessHit(tags, Strings.FormatReasonKeyword("ArmorTypePower"));
        }
        if (Sets.FirstOrDefault(s => keywords.Contains(s.Keyword)) is { Tag: { } set } row)
        {
            return new FisGuessHit([set], Strings.FormatReasonKeyword(row.Keyword));
        }
        if (keywords.Contains("ma_VaultSuit"))
        {
            return new FisGuessHit(["VaultSuit"], Strings.FormatReasonKeyword("ma_VaultSuit"));
        }
        if (keywords.Contains("ArmorTypeHat") && Within(slots, Head))
        {
            return new FisGuessHit(["Hat"], Strings.FormatReasonKeyword("ArmorTypeHat"));
        }
        if (Shape(slots) is { } shape)
        {
            return new FisGuessHit(shape, Strings.FormatReasonSlots(List(slots)));
        }
        return Rated(slots, rating) is { } rated
            ? new FisGuessHit(rated, Strings.FormatReasonSlotsRating(List(slots), rating.ToString(CultureInfo.CurrentCulture)))
            : new FisGuessHit(["Clothes"], Strings.FormatReasonSlots(List(slots)));
    }

    // worn in one small place
    private static string[]? Shape(IReadOnlySet<int> slots) =>
        Within(slots, [Ring]) ? ["Ring"]
        : Within(slots, [Neck]) ? ["Neck"]
        : Within(slots, Hands) ? ["Gloves"]
        : Within(slots, [47]) ? ["Eyes"]
        : Within(slots, Mouth) ? ["Mask"]
        : null;

    // head gear, armor pieces and full suits, told apart by armor rating
    private static string[]? Rated(IReadOnlySet<int> slots, double rating) =>
        Within(slots, Head) ? (rating > 0 ? (Face.All(slots.Contains) ? ["FullHelm", "Helm"] : ["Helm"]) : ["Hat"])
        : Within(slots, [.. Pieces.Select(p => p.Slot), .. Hands]) ? Piece(slots)
        : slots.Contains(Body) && Pieces.All(p => slots.Contains(p.Slot)) ? (rating > 0 ? ["FullArmor"] : ["FullOutfit"])
        : null;

    // one armor piece by its slot, else any
    private static string[] Piece(IReadOnlySet<int> slots) =>
        Pieces.Where(p => slots.Contains(p.Slot)).ToList() is [var only] ? [only.Piece, "Armor"] : ["Armor"];

    private static bool Within(IReadOnlySet<int> slots, IEnumerable<int> allowed) => slots.IsSubsetOf(allowed);

    private static string List(IReadOnlySet<int> slots) => Punctuation.List(slots.Order());
}
