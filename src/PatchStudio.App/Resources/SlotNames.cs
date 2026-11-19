// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda;
using PatchStudio.Core.Records;

namespace PatchStudio.Resources;

/// <summary>What each biped slot is for: the game's own name, or for slots it leaves unnamed, what mods' menus call it, with what real load orders put there in brackets.</summary>
internal static class SlotNames
{
    /// <returns>Its number when there are no words for it.</returns>
    public static string Of(GameCategory game, int slot) =>
        Strings.ResourceManager.GetString(string.Create(CultureInfo.InvariantCulture, $"Slot{game}_{slot}"), Strings.Culture) ?? slot.ToString(CultureInfo.CurrentCulture);

    public static IReadOnlyDictionary<int, string> For(GameRelease release) => BipedSlots.All.ToDictionary(s => s, s => Of(release.ToCategory(), s));

    public static string Group(SlotGroupKind kind) => kind switch
    {
        SlotGroupKind.Head => Strings.SlotGroupHead,
        SlotGroupKind.Torso => Strings.SlotGroupTorso,
        SlotGroupKind.Arms => Strings.SlotGroupArms,
        SlotGroupKind.Legs => Strings.SlotGroupLegs,
        SlotGroupKind.Limbs => Strings.SlotGroupLimbs,
        SlotGroupKind.Pelvis => Strings.SlotGroupPelvis,
        SlotGroupKind.Accessories => Strings.SlotGroupAccessories,
        _ => kind.ToString(),
    };
}
