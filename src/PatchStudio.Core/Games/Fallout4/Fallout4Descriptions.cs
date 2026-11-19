// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Fallout4;

namespace PatchStudio.Core.Games.Fallout4;

/// <summary>The description Fallout 4 shows for the records that keep one.</summary>
internal static class Fallout4Descriptions
{
    public static bool Has(IMajorRecordGetter record) => record is IArmorGetter or IWeaponGetter or IBookGetter or IMagicEffectGetter or IPerkGetter or IAmmunitionGetter or ISpellGetter or IIngestibleGetter;

    public static string? Of(IMajorRecordGetter record) => record switch
    {
        IArmorGetter r => r.Description?.String,
        IWeaponGetter r => r.Description?.String,
        IBookGetter r => r.Description?.String,
        IMagicEffectGetter r => r.Description?.String,
        IPerkGetter r => r.Description?.String,
        IAmmunitionGetter r => r.Description?.String,
        ISpellGetter r => r.Description?.String,
        IIngestibleGetter r => r.Description?.String,
        _ => null,
    };

    public static void Set(IMajorRecord record, string text) => _ = record switch
    {
        IArmor r => r.Description = text,
        IWeapon r => r.Description = text,
        IBook r => r.Description = text,
        IMagicEffect r => r.Description = text,
        IPerk r => r.Description = text,
        IAmmunition r => r.Description = text,
        ISpell r => r.Description = text,
        IIngestible r => r.Description = text,
        _ => throw new NotSupportedException($"{record.GetType().Name} keeps no description"),
    };
}
