// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Export;

/// <summary>A record of a built plugin that can be copied into another plugin of the same game.</summary>
/// <param name="Record">The record.</param>
/// <param name="Parents">The records it sits inside, innermost first.</param>
/// <param name="Override">Copies it as an override, with its parents' headers.</param>
/// <param name="Duplicate">Copies it as a new record under the key given.</param>
internal sealed record PatchRecord(IMajorRecordGetter Record, IReadOnlyList<IMajorRecordGetter> Parents, Action<IMod> Override, Action<IMod, FormKey> Duplicate)
{
    public static IReadOnlyList<IMajorRecordGetter> ParentsOf(IModContext context)
    {
        var parents = new List<IMajorRecordGetter>();
        for (var parent = context.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent.Record is IMajorRecordGetter record)
            {
                parents.Add(record);
            }
        }
        return parents;
    }
}
