// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>A field holding one form that an Edit can set.</summary>
public enum RecordLink
{
    /// <summary>A cell's location.</summary>
    Location,

    /// <summary>A location's parent location.</summary>
    ParentLocation,

    /// <summary>A Fallout 4 weapon's ammunition.</summary>
    Ammo,

    /// <summary>A cell's lighting template.</summary>
    LightingTemplate,

    /// <summary>A cell's image space.</summary>
    ImageSpace,

    /// <summary>A cell's music type.</summary>
    Music,

    /// <summary>A cell's acoustic space.</summary>
    AcousticSpace,

    /// <summary>A cell's encounter zone.</summary>
    EncounterZone,

    /// <summary>The region a cell takes its sky and weather from.</summary>
    SkyRegion,

    /// <summary>The attach point keyword a Fallout 4 object modification fills.</summary>
    AttachPoint,

    /// <summary>A Fallout 4 weapon's or armor's instance naming rules.</summary>
    InstanceNamingRule,

    /// <summary>The workbench keyword a recipe is crafted at.</summary>
    WorkbenchKeyword,

    /// <summary>The record a recipe creates.</summary>
    CreatedObject,

    /// <summary>The leveled list a Fallout 4 weapon gives an NPC carrying it ammunition from.</summary>
    NpcAmmoList,

    /// <summary>The base object a placed reference places.</summary>
    BaseObject,

    /// <summary>An NPC's race, or the race an armor is for, which is read only.</summary>
    Race,

    /// <summary>An NPC's class.</summary>
    Class,

    /// <summary>An NPC's combat style.</summary>
    CombatStyle,

    /// <summary>The outfit an NPC wears by default.</summary>
    DefaultOutfit,

    /// <summary>The outfit an NPC wears to sleep.</summary>
    SleepOutfit,

    /// <summary>An NPC's voice type.</summary>
    VoiceType,

    /// <summary>The armor an NPC wears as its skin.</summary>
    Skin,

    /// <summary>The NPC or leveled NPC an NPC takes what its template flags name from.</summary>
    Template,

    /// <summary>The worldspace a worldspace takes its land and the like from.</summary>
    ParentWorldspace,

    /// <summary>The global whose value is a leveled list's chance of none in place of its own.</summary>
    ChanceGlobal,

    /// <summary>The projectile ammunition fires.</summary>
    Projectile,

    /// <summary>The leveled list an NPC's body holds once it dies.</summary>
    DeathItem,
}

/// <summary>Sets a field holding one form.</summary>
/// <param name="Link">Which field.</param>
/// <param name="Value">The form; null empties the field.</param>
public sealed record SetLink(RecordLink Link, FormKey? Value) : Change;
