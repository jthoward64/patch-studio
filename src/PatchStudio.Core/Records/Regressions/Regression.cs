// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Records.Regressions;

/// <summary>A field the winner puts back.</summary>
/// <param name="Field">The field.</param>
/// <param name="Setter">The last plugin below the winner that changed it on purpose.</param>
/// <param name="Source">The setter's version, holding only the checked fields, to restore the value from.</param>
internal sealed record RegressionSetter(CopiedField Field, ModKey Setter, IMajorRecordGetter Source)
{
    /// <summary>Whether the setter carries the Bash tag for the field's group, or no tag covers the field.</summary>
    public bool Tagged { get; init; }

    /// <summary>Whether Health reports it: not a field that only names the record, nor one whose setter the winner masters, as its author could see the change.</summary>
    public bool Reported { get; init; }
}

/// <summary>A record whose winning override puts back fields lower plugins changed on purpose.</summary>
/// <param name="Record">The record.</param>
/// <param name="Kind">Its type's checks.</param>
/// <param name="Winner">The plugin whose version wins.</param>
/// <param name="Fields">The fields it puts back.</param>
/// <param name="Won">The winner's version, holding only the checked fields.</param>
internal sealed record Regression(FormKey Record, RegressionKind Kind, ModKey Winner, IReadOnlyList<RegressionSetter> Fields, IMajorRecordGetter Won);
