// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>A numeric field an Edit can set.</summary>
public enum RecordField
{
    /// <summary>Carry weight.</summary>
    Weight,

    /// <summary>Gold or cap value.</summary>
    Value,

    /// <summary>An armor's rating.</summary>
    ArmorRating,

    /// <summary>A weapon's base damage.</summary>
    Damage,
}

/// <summary>Sets a numeric field.</summary>
/// <param name="Target">The record changed.</param>
/// <param name="Field">Which field.</param>
/// <param name="Value">The new value.</param>
public sealed record SetField(FormKey Target, RecordField Field, double Value) : Edit;
