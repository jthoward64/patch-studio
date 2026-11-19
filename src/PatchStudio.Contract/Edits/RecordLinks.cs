// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>What each <see cref="RecordLink"/> holds.</summary>
public static class RecordLinks
{
    /// <summary>The type of record a link holds, as <see cref="IRecordContext.RecordType"/> names it; null where it holds any of several, as a base object does.</summary>
    public static string? Takes(RecordLink link) => link switch
    {
        RecordLink.Location or RecordLink.ParentLocation => "Location",
        RecordLink.Ammo => "Ammunition",
        RecordLink.AttachPoint or RecordLink.WorkbenchKeyword => "Keyword",
        RecordLink.InstanceNamingRule => "InstanceNamingRules",
        RecordLink.BaseObject or RecordLink.CreatedObject => null,
        RecordLink.NpcAmmoList or RecordLink.DeathItem => "LeveledItem",
        RecordLink.LightingTemplate => "LightingTemplate",
        RecordLink.ImageSpace => "ImageSpace",
        RecordLink.Music => "MusicType",
        RecordLink.AcousticSpace => "AcousticSpace",
        RecordLink.EncounterZone => "EncounterZone",
        RecordLink.SkyRegion => "Region",
        RecordLink.Race => "Race",
        RecordLink.Class => "Class",
        RecordLink.CombatStyle => "CombatStyle",
        RecordLink.DefaultOutfit or RecordLink.SleepOutfit => "Outfit",
        RecordLink.VoiceType => "VoiceType",
        RecordLink.Skin => "Armor",
        RecordLink.Template or RecordLink.ChanceGlobal => null,
        RecordLink.ParentWorldspace => "Worldspace",
        RecordLink.Projectile => "Projectile",
        _ => throw new ArgumentOutOfRangeException(nameof(link), link, null),
    };
}
