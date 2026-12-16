// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Games.Skyrim;

/// <summary>The description Skyrim shows for the records that keep one.</summary>
internal static class SkyrimDescriptions
{
    public static bool Has(IMajorRecordGetter record) => record is IArmorGetter or IWeaponGetter or IBookGetter or IMagicEffectGetter or IPerkGetter or IAmmunitionGetter or ISpellGetter or IScrollGetter or IIngestibleGetter or IShoutGetter or IClassGetter or IRaceGetter
        or IMessageGetter or ILoadScreenGetter or IActorValueInformationGetter;

    public static string? Of(IMajorRecordGetter record) => record switch
    {
        IArmorGetter r => r.Description?.String,
        IWeaponGetter r => r.Description?.String,
        IBookGetter r => r.Description?.String,
        IMagicEffectGetter r => r.Description?.String,
        IPerkGetter r => r.Description?.String,
        IAmmunitionGetter r => r.Description?.String,
        ISpellGetter r => r.Description?.String,
        IScrollGetter r => r.Description?.String,
        IIngestibleGetter r => r.Description?.String,
        IShoutGetter r => r.Description?.String,
        IClassGetter r => r.Description?.String,
        IRaceGetter r => r.Description?.String,
        IMessageGetter r => r.Description?.String,
        ILoadScreenGetter r => r.Description?.String,
        IActorValueInformationGetter r => r.Description?.String,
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
        IScroll r => r.Description = text,
        IIngestible r => r.Description = text,
        IShout r => r.Description = text,
        IClass r => r.Description = text,
        IRace r => r.Description = text,
        IMessage r => r.Description = text,
        ILoadScreen r => r.Description = text,
        IActorValueInformation r => r.Description = text,
        _ => throw new NotSupportedException($"{record.GetType().Name} keeps no description"),
    };
}
