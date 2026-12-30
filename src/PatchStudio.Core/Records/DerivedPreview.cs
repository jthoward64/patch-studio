// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records.Merges;
using PatchStudio.Core.Records.Regressions;

namespace PatchStudio.Core.Records;

/// <summary>What the derived layers would change of one record, were they in the project with nothing chosen otherwise.</summary>
internal static class DerivedPreview
{
    /// <returns>Each layer that would change it, with what writes its changes into the record.</returns>
    /// <param name="data">The modlist's data.</param>
    /// <param name="record">The record.</param>
    public static IEnumerable<(DerivedLayer Layer, Action<IMajorRecord> Write)> Of(GameData data, RecordSummary record)
    {
        foreach (var merged in MergeScan.Of(data, record))
        {
            yield return (DerivedLayer.MergedLists, r => merged.Kind.Write(r, merged.Entries, merged.Fields));
        }
        foreach (var regressed in RegressionScan.Of(data, record))
        {
            List<RegressionSetter> picked = [.. regressed.Fields.Where(f => FieldPicks.Default.Picked(new(record.FormKey, f.Field.Name), f.Tagged))];
            if (picked.Count > 0)
            {
                yield return (DerivedLayer.RestoredFields, r => picked.ForEach(f => f.Field.CopyIn(r, f.Source)));
            }
        }
    }
}
