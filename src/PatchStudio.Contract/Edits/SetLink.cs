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

    /// <summary>The base object a placed reference places.</summary>
    BaseObject,
}

/// <summary>Sets a field holding one form.</summary>
/// <param name="Link">Which field.</param>
/// <param name="Value">The form; null empties the field.</param>
public sealed record SetLink(RecordLink Link, FormKey? Value) : Change;
