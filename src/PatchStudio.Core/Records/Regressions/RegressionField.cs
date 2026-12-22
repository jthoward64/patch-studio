// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Records.Regressions;

/// <summary>A field whose change by a plugin is a deliberate one that a winning override should not put back.</summary>
/// <param name="Field">The field.</param>
/// <param name="KeepsBlank">Whether leaving the field out is a value of its own; a version leaving it out is passed over when not.</param>
/// <param name="Applies">Whether the field counts for the record, read from its winning version; always when null.</param>
internal record RegressionField(CopiedField Field, bool KeepsBlank, Func<IMajorRecordGetter, bool>? Applies = null)
{
    /// <summary>The Bash tags of Wrye Bash's group holding the field, any of which a plugin carries to change it; empty where the game has none for it.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    /// <summary>Whether Health reports the field when a winner puts it back.</summary>
    public bool Reported { get; init; } = true;

    /// <summary>The version that last changed the field on purpose, when the winner does not keep its value (PJM <c>GetLastOverrideWithElementUnlikeBase</c>).</summary>
    /// <param name="versions">The record's readable versions in load order, the winner last.</param>
    /// <param name="based">The plugins whose changes are the base game's.</param>
    /// <param name="blank">A new empty record of the type.</param>
    public virtual RegressionSetter? Find(IReadOnlyList<(ModKey Plugin, IMajorRecordGetter Slim)> versions, IReadOnlySet<ModKey> based, Func<IMajorRecord> blank)
    {
        var master = Field.Value(versions[0].Slim);
        var lastBase = master;
        (int Index, object? Value)? deliberate = null;
        for (var i = 1; i < versions.Count; i++)
        {
            var value = Field.Value(versions[i].Slim);
            if (value is null && !KeepsBlank)
            {
                continue;
            }
            if (based.Contains(versions[i].Plugin))
            {
                lastBase = value;
            }
            else if (!FieldValues.Same(value, master) && !FieldValues.Same(value, lastBase))
            {
                deliberate = (i, value);
            }
        }
        return deliberate is { } set && set.Index < versions.Count - 1 && !FieldValues.Same(Field.Value(versions[^1].Slim), set.Value)
            ? new(Field, versions[set.Index].Plugin, versions[set.Index].Slim)
            : null;
    }
}
