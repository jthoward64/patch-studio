// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Records.Regressions;

/// <summary>A list of links where each entry a plugin adds should stay: one a non-base version lists and the winner lacks is put back, and restoring it adds
/// the missing entries to the winner's own (PJM <c>CheckMissingRegionNames</c>, FO4Check_PreVisbines.pas 4493-4550).</summary>
internal sealed record UnionField(CopiedField Field, Func<IMajorRecordGetter, bool>? Applies = null) : RegressionField(Field, KeepsBlank: true, Applies)
{
    /// <summary>The last plugin adding an entry the winner lacks, with a record holding the winner's list and every missing entry after it.</summary>
    public override RegressionSetter? Find(IReadOnlyList<(ModKey Plugin, IMajorRecordGetter Slim)> versions, IReadOnlySet<ModKey> based, Func<IMajorRecord> blank)
    {
        var winner = versions[^1].Slim;
        HashSet<FormKey> held = [.. Links(winner).Select(l => l.FormKey)];
        List<(ModKey Plugin, IFormLinkGetter Link)> missing = [];
        foreach (var (plugin, slim) in versions.Take(versions.Count - 1).Where(v => !based.Contains(v.Plugin)))
        {
            missing.AddRange(Links(slim).Where(l => !l.IsNull && held.Add(l.FormKey)).Select(l => (plugin, l)));
        }
        if (missing.Count == 0)
        {
            return null;
        }
        var restored = blank();
        Field.CopyIn(restored, winner);
        if (List(restored) is null)
        {
            Field.CopyIn(restored, versions.First(v => v.Plugin == missing[0].Plugin).Slim);
            List(restored)!.Clear();
        }
        foreach (var (_, link) in missing)
        {
            List(restored)!.Add(link);
        }
        return new(Field, missing[^1].Plugin, restored);
    }

    private IEnumerable<IFormLinkGetter> Links(IMajorRecordGetter record) =>
        record.GetType().GetProperty(Field.Name)?.GetValue(record) is IEnumerable list ? list.OfType<IFormLinkGetter>() : [];

    private IList? List(IMajorRecordGetter record) => record.GetType().GetProperty(Field.Name)?.GetValue(record) as IList;
}
