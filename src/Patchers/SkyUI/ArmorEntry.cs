// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.SkyUI;

/// <summary>Fills an armor's entry as <c>processArmorClass</c>, <c>processArmorPartMask</c>, <c>processMaterialKeywords</c>, <c>processArmorOther</c> and <c>processArmorBaseId</c> do, in that order.</summary>
internal static class ArmorEntry
{
    private const uint ClothesWeddingWreath = 0x08895A;
    private const uint DlcClothesVampireLordArmor = 0x011A84;
    private const double Light = 0;
    private const double Heavy = 1;
    private const double Clothing = 3;
    private const double Jewelry = 4;

    // Armor.PARTMASK_PRECEDENCE with each part's EQUIP_ value, display and processArmorOther class
    private static readonly (uint Bit, double? Equip, string? Display, double? Class)[] Precedence =
    [
        (0x4, 3, "Body", Clothing),
        (0x2, 1, "Head", Clothing),
        (0x8, 5, "Hands", Clothing),
        (0x10, 4, "Forearms", Clothing),
        (0x80, 8, "Feet", Clothing),
        (0x100, 7, "Calves", Clothing),
        (0x200, 6, "Shield", Clothing),
        (0x20, 10, "Amulet", Jewelry),
        (0x40, 12, "Ring", Jewelry),
        (0x800, 2, "Head", Clothing),
        (0x2000, 11, "Ears", Jewelry),
        (0x1, 0, "Head", Clothing),
        (0x1000, 9, "Circlet", Jewelry),
        (0x400, 13, "Tail", Clothing),
        .. Enumerable.Range(14, 18).Select(i => (1u << i, (double?)null, (string?)null, (double?)null)),
    ];

    public static void Fill(InventoryEntry entry, IArmorGetter armor, uint baseId)
    {
        var mask = (uint)(armor.BodyTemplate?.FirstPersonFlags ?? 0);
        entry.Set("formType", InventoryEntry.ArmorForm, "Armor");
        entry.Set("partMask", (double)mask, $"Slots 0x{mask:X}");

        // the game's weight class: 0 light, 1 heavy, 2 none, which SkyUI turns into null
        _ = armor.BodyTemplate?.ArmorType switch
        {
            ArmorType.LightArmor => Weight(entry, Light, "Light", "Armor type Light"),
            ArmorType.HeavyArmor => Weight(entry, Heavy, "Heavy", "Armor type Heavy"),
            _ when entry.Keywords.Contains("VendorItemClothing") => Weight(entry, Clothing, "Clothing", "VendorItemClothing"),
            _ when entry.Keywords.Contains("VendorItemJewelry") => Weight(entry, Jewelry, "Jewelry", "VendorItemJewelry"),
            _ => Weight(entry, null, "Other", "No weight class or vendor keyword SkyUI reads"),
        };

        var main = Precedence.FirstOrDefault(p => (mask & p.Bit) != 0);
        var slot = main.Bit == 0 ? null : $"Slot {30 + uint.TrailingZeroCount(main.Bit)}";
        if (main.Display is { } display)
        {
            entry.Set("subType", main.Equip, $"{slot}, the first in SkyUI's order");
            entry.Set("subTypeDisplay", display, $"{slot}, the first in SkyUI's order");
        }
        else if (main.Bit != 0)
        {
            entry.Set("subType", (double)main.Bit, $"{slot}, which SkyUI does not name");
        }

        Materials.Fill(entry);

        if (entry.Members["weightClass"] is null && main.Class is { } other)
        {
            Weight(entry, other, other == Clothing ? "Clothing" : "Jewelry", $"No weight class or vendor keyword; {slot} is {main.Display}");
        }
        if (baseId == ClothesWeddingWreath)
        {
            Weight(entry, Jewelry, "Jewelry", "Base form ID 0x08895A (wedding wreath)");
        }
        if (baseId == DlcClothesVampireLordArmor)
        {
            entry.Set("subType", 3d, "Base form ID 0x011A84 (vampire lord armor)");
            entry.Set("subTypeDisplay", "Body", "Base form ID 0x011A84 (vampire lord armor)");
        }
    }

    private static bool Weight(InventoryEntry entry, double? value, string display, string source)
    {
        entry.Set("weightClass", value, source);
        entry.Set("weightClassDisplay", display, source);
        return true;
    }
}
