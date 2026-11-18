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
}

/// <summary>Sets a field holding one form.</summary>
/// <param name="Link">Which field.</param>
/// <param name="Value">The form; null empties the field.</param>
public sealed record SetLink(RecordLink Link, FormKey? Value) : Change;
