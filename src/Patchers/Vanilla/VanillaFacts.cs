// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Facts;
using static PatchStudio.Patchers.Kit.FactSay;

namespace PatchStudio.Patchers.Vanilla;

/// <summary>Which of the games' own keywords say what piece of an outfit an item is, in Skyrim and in Fallout 4.</summary>
internal static class VanillaFacts
{
    public static IReadOnlyList<FactKeywords> All { get; } =
    [
        Says("ArmorCuirass", Is("piece", "armorBody")),
        Says("ClothingBody", Is("piece", "clothingBody")),
        Says("ArmorHelmet", Is("piece", "helmet")),
        Says("ClothingHead", Is("piece", "hat")),
        Says("ArmorGauntlets", Is("piece", "armorHands")),
        Says("ClothingHands", Is("piece", "clothingHands")),
        Says("ArmorBoots", Is("piece", "armorFeet")),
        Says("ClothingFeet", Is("piece", "clothingFeet")),
        Says("ArmorShield", Is("piece", "shield")),
        Says("ClothingCirclet", Is("piece", "circlet")),
        Says("ClothingNecklace", Is("piece", "necklace")),
        Says("ClothingRing", Is("piece", "ring")),
        Says("ClothingRich", Is("wealth", "rich")),
        Says("ClothingPoor", Is("wealth", "poor")),
        Says("ArmorBodyPartChest", Is("piece", "armorBody", "clothingBody")),
        Says("ArmorBodyPartHead", Is("piece", "helmet", "hat")),
        Says("ArmorTypeHelmet", Is("piece", "helmet")),
        Says("ArmorTypeHat", Is("piece", "hat")),
        Says("ArmorBodyPartHands", Is("piece", "armorHands", "clothingHands")),
        Says("ArmorBodyPartFeet", Is("piece", "armorFeet", "clothingFeet")),
    ];
}
