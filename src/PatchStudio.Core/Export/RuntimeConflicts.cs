// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Export;

public static class RuntimeConflicts
{
    /// <summary>Edits a plugin carries that runtime frameworks undo in game, since they apply after every plugin.</summary>
    /// <param name="plan">Which writer writes which Edits.</param>
    /// <param name="baseline">What runtime frameworks do to a record.</param>
    /// <param name="records">The records the Edits target.</param>
    public static IReadOnlyList<string> Find(ExportPlan plan, Func<IRecordContext, IReadOnlyList<Edit>> baseline, IReadOnlyDictionary<FormKey, IRecordContext> records)
    {
        var conflicts = new List<string>();
        foreach (var edit in plan.Assignments.Where(a => a.Writer.Info.Id == EspWriter.Id).SelectMany(a => a.Edits).Select(e => e.Edit))
        {
            if (!records.TryGetValue(edit.Target, out var record))
            {
                continue;
            }
            var runtime = baseline(record);
            var undone = edit switch
            {
                RemoveKeyword remove => runtime.OfType<AddKeyword>().Any(a => a.Keyword == remove.Keyword) ? "a runtime framework adds the keyword back" : null,
                SetName or AddNameTag => runtime.Any(e => e is SetName) ? "a runtime framework renames the record" : null,
                SetField set => runtime.OfType<SetField>().Any(f => f.Field == set.Field) ? $"a runtime framework sets {set.Field}" : null,
                _ => null,
            };
            if (undone is not null)
            {
                conflicts.Add($"{record.Name ?? record.EditorId ?? record.FormKey.ToString()}: {undone}, so the plugin's {Describe(edit)} does not last");
            }
        }
        return [.. conflicts.Distinct(StringComparer.Ordinal)];
    }

    private static string Describe(Edit edit) => edit switch
    {
        RemoveKeyword => "keyword removal",
        SetField set => $"{set.Field}",
        _ => "name",
    };
}
