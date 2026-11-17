// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.SkyUI;

/// <summary>Weight class and slot, from <c>processArmorClass</c>, <c>processArmorPartMask</c>, <c>processArmorOther</c> and <c>processArmorBaseId</c>.</summary>
internal static class ArmorColumns
{
    private const uint ClothesWeddingWreath = 0x08895A;
    private const uint DlcClothesVampireLordArmor = 0x011A84;

    // Armor.PARTMASK_PRECEDENCE, then every other bit low to high
    private static readonly (uint Bit, string? Display, string? Class)[] Precedence =
    [
        (0x4, "Body", "Clothing"),
        (0x2, "Head", "Clothing"),
        (0x8, "Hands", "Clothing"),
        (0x10, "Forearms", "Clothing"),
        (0x80, "Feet", "Clothing"),
        (0x100, "Calves", "Clothing"),
        (0x200, "Shield", "Clothing"),
        (0x20, "Amulet", "Jewelry"),
        (0x40, "Ring", "Jewelry"),
        (0x800, "Head", "Clothing"),
        (0x2000, "Ears", "Jewelry"),
        (0x1, "Head", "Clothing"),
        (0x1000, "Circlet", "Jewelry"),
        (0x400, "Tail", "Clothing"),
        .. Enumerable.Range(14, 18).Select(i => (1u << i, (string?)null, (string?)null)),
    ];

    public static IEnumerable<PreviewRow> Of(IArmorGetter armor, uint baseId, IReadOnlySet<string> keywords)
    {
        var mask = (uint)(armor.BodyTemplate?.FirstPersonFlags ?? 0);
        var main = Precedence.FirstOrDefault(p => (mask & p.Bit) != 0);
        var slot = main.Bit == 0 ? null : $"Slot {30 + uint.TrailingZeroCount(main.Bit)}";

        // the game's weight class: 0 light, 1 heavy, 2 none
        PreviewRow weight = armor.BodyTemplate?.ArmorType switch
        {
            ArmorType.LightArmor => new("Weight class", "Light", "Armor type Light"),
            ArmorType.HeavyArmor => new("Weight class", "Heavy", "Armor type Heavy"),
            _ when keywords.Contains("VendorItemClothing") => new("Weight class", "Clothing", "VendorItemClothing"),
            _ when keywords.Contains("VendorItemJewelry") => new("Weight class", "Jewelry", "VendorItemJewelry"),
            _ when main.Class is { } other => new("Weight class", other, $"No weight class or vendor keyword; {slot} is {main.Display}"),
            _ => new("Weight class", "Other", "No weight class, vendor keyword or slot SkyUI names"),
        };
        PreviewRow part = main.Display is { } display
            ? new("Slot", display, $"{slot}, the first in SkyUI's order")
            : new("Slot", "", "No slot SkyUI names");
        if (baseId == ClothesWeddingWreath)
        {
            weight = new("Weight class", "Jewelry", "Base form ID 0x08895A (wedding wreath)");
        }
        if (baseId == DlcClothesVampireLordArmor)
        {
            part = new("Slot", "Body", "Base form ID 0x011A84 (vampire lord armor)");
        }
        return [weight, part];
    }
}
