// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.SkyUI;

/// <summary>Weapon type, from <c>processWeaponType</c> and <c>processWeaponBaseId</c>.</summary>
internal static class WeaponColumns
{
    private static readonly HashSet<uint> Pickaxes = [0x0E3C16, 0x06A707, 0x1019D4];
    private static readonly HashSet<uint> WoodAxes = [0x02F2F4, 0x0AE086];

    public static PreviewRow Of(IWeaponGetter weapon, uint baseId, IReadOnlySet<string> keywords)
    {
        if (Pickaxes.Contains(baseId))
        {
            return new("Type", "Pickaxe", $"Base form ID 0x{baseId:X6}");
        }
        if (WoodAxes.Contains(baseId))
        {
            return new("Type", "Wood Axe", $"Base form ID 0x{baseId:X6}");
        }
        var animation = weapon.Data?.AnimationType;
        var source = $"Animation type {animation}";
        return (int?)animation switch
        {
            0 => new("Type", "Melee", source),
            1 => new("Type", "Sword", source),
            2 => new("Type", "Dagger", source),
            3 => new("Type", "War Axe", source),
            4 => new("Type", "Mace", source),
            5 => new("Type", "Greatsword", source),
            6 when keywords.Contains("WeapTypeWarhammer") => new("Type", "Warhammer", source + " and WeapTypeWarhammer"),
            6 => new("Type", "Battleaxe", source),
            7 => new("Type", "Bow", source),
            8 => new("Type", "Staff", source),
            9 => new("Type", "Crossbow", source),
            _ => new("Type", "Weapon", source),
        };
    }
}
