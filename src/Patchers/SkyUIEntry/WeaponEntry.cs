// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.SkyUIEntry;

/// <summary>Fills a weapon's entry as <c>processWeaponType</c>, <c>processMaterialKeywords</c> and <c>processWeaponBaseId</c> do, in that order.</summary>
internal static class WeaponEntry
{
    private static readonly HashSet<uint> Pickaxes = [0x0E3C16, 0x06A707, 0x1019D4];
    private static readonly HashSet<uint> WoodAxes = [0x02F2F4, 0x0AE086];

    public static void Fill(InventoryEntry entry, IWeaponGetter weapon, uint baseId)
    {
        var animation = weapon.Data?.AnimationType;
        var source = Strings.FormatAnimationType(animation);
        entry.Set("formType", InventoryEntry.WeaponForm, "Weapon");
        if (animation is { } known)
        {
            entry.Set("weaponType", (double)(int)known, source);
        }
        var (type, display) = (int?)animation switch
        {
            0 => (0d, "Melee"),
            1 => (1d, "Sword"),
            2 => (2d, "Dagger"),
            3 => (3d, "War Axe"),
            4 => (4d, "Mace"),
            5 => (5d, "Greatsword"),
            6 when entry.Keywords.Contains("WeapTypeWarhammer") => (7d, "Warhammer"),
            6 => (6d, "Battleaxe"),
            7 => (8d, "Bow"),
            8 => (10d, "Staff"),
            9 => (9d, "Crossbow"),
            _ => ((double?)null, "Weapon"),
        };
        if (type == 7)
        {
            source = Strings.FormatAndWarhammer(source);
        }
        entry.Set("subType", type, source);
        entry.Set("subTypeDisplay", display, source);

        Materials.Fill(entry);

        if (Pickaxes.Contains(baseId))
        {
            entry.Set("subType", 11d, BaseForm(baseId));
            entry.Set("subTypeDisplay", "Pickaxe", BaseForm(baseId));
        }
        if (WoodAxes.Contains(baseId))
        {
            entry.Set("subType", 12d, BaseForm(baseId));
            entry.Set("subTypeDisplay", "Wood Axe", BaseForm(baseId));
        }
    }

    private static string BaseForm(uint id) => Strings.FormatBaseFormId($"0x{id:X6}");
}
