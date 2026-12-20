// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Records.Regressions;

/// <summary>A list where each entry a plugin adds should stay: one a non-base version lists and the winner lacks is put back, and restoring it adds
/// the missing entries to the winner's own (PJM <c>CheckMissingRegionNames</c>, FO4Check_PreVisbines.pas 4493-4550). An entry is known by its link: itself for
/// a list of links, else the first link it holds, such as a faction rank's faction.</summary>
internal sealed record UnionField(CopiedField Field, Func<IMajorRecordGetter, bool>? Applies = null) : RegressionField(Field, KeepsBlank: true, Applies)
{
    /// <summary>The last plugin adding an entry the winner lacks, with a record holding the winner's list and every missing entry after it.</summary>
    public override RegressionSetter? Find(IReadOnlyList<(ModKey Plugin, IMajorRecordGetter Slim)> versions, IReadOnlySet<ModKey> based, Func<IMajorRecord> blank)
    {
        var winner = versions[^1].Slim;
        HashSet<FormKey> held = [.. Entries(winner).Select(e => e.Key)];
        List<(ModKey Plugin, object Entry)> missing = [];
        foreach (var (plugin, slim) in versions.Take(versions.Count - 1).Where(v => !based.Contains(v.Plugin)))
        {
            missing.AddRange(Entries(slim).Where(e => !e.Key.IsNull && held.Add(e.Key)).Select(e => (plugin, e.Entry)));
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
        foreach (var (_, entry) in missing)
        {
            List(restored)!.Add(entry);
        }
        return new(Field, missing[^1].Plugin, restored);
    }

    private IEnumerable<(FormKey Key, object Entry)> Entries(IMajorRecordGetter record) =>
        record.GetType().GetProperty(Field.Name)?.GetValue(record) is IEnumerable list ? list.Cast<object>().Select(e => (Key(e), e)) : [];

    private static FormKey Key(object entry) => entry is IFormLinkGetter link ? link.FormKey
        : entry.GetType().GetProperties().Select(p => p.GetValue(entry)).OfType<IFormLinkGetter>().FirstOrDefault()?.FormKey ?? FormKey.Null;

    private IList? List(IMajorRecordGetter record) => record.GetType().GetProperty(Field.Name)?.GetValue(record) as IList;
}
