// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Core.Records;

/// <summary>Which of a game's record types are items.</summary>
internal static class ItemTypes
{
    public static IReadOnlyList<(ItemKind Kind, Type Getter)> For(GameRelease release) => release.ToCategory() switch
    {
        GameCategory.Skyrim =>
        [
            (ItemKind.Armor, typeof(Mutagen.Bethesda.Skyrim.IArmorGetter)),
            (ItemKind.Weapon, typeof(Mutagen.Bethesda.Skyrim.IWeaponGetter)),
        ],
        GameCategory.Fallout4 =>
        [
            (ItemKind.Armor, typeof(Mutagen.Bethesda.Fallout4.IArmorGetter)),
            (ItemKind.Weapon, typeof(Mutagen.Bethesda.Fallout4.IWeaponGetter)),
        ],
        _ => throw new NotSupportedException($"Unsupported game: {release}"),
    };
}
