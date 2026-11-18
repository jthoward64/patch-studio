// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Records;

/// <summary>The biped slots armors and armor addons take, in each game's record shape.</summary>
public static class BipedSlotMask
{
    /// <returns>Null for a record without biped slots.</returns>
    public static IReadOnlySet<int>? Of(IMajorRecordGetter record) => Flags(record) is { } flags ? BipedSlotFlags.Slots(flags) : null;

    /// <summary>Whether records with this Mutagen getter interface carry biped slots.</summary>
    public static bool On(Type getter) =>
        getter == typeof(Skyrim.IArmorGetter) || getter == typeof(Skyrim.IArmorAddonGetter)
        || getter == typeof(Fallout4.IArmorGetter) || getter == typeof(Fallout4.IArmorAddonGetter);

    /// <summary>Whether two versions of an armor differ in their body template only by its biped slots.</summary>
    public static bool OnlySlotsDiffer(IMajorRecordGetter before, IMajorRecordGetter after) => (before, after) switch
    {
        (Skyrim.IArmorGetter a, Skyrim.IArmorGetter b) => (a.BodyTemplate is null) == (b.BodyTemplate is null)
            && (a.BodyTemplate is null || (a.BodyTemplate.Flags, a.BodyTemplate.ArmorType, a.BodyTemplate.ActsLike44) == (b.BodyTemplate!.Flags, b.BodyTemplate.ArmorType, b.BodyTemplate.ActsLike44)),
        (Fallout4.IArmorGetter, Fallout4.IArmorGetter) => true,
        _ => false,
    };

    private static uint? Flags(IMajorRecordGetter record) => record switch
    {
        Skyrim.IArmorGetter armor => (uint)(armor.BodyTemplate?.FirstPersonFlags ?? 0),
        Skyrim.IArmorAddonGetter addon => (uint)(addon.BodyTemplate?.FirstPersonFlags ?? 0),
        Fallout4.IArmorGetter armor => (uint)(armor.BipedBodyTemplate?.FirstPersonFlags ?? 0),
        Fallout4.IArmorAddonGetter addon => (uint)(addon.BodyTemplate?.FirstPersonFlags ?? 0),
        _ => null,
    };
}
