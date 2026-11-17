// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Export;

/// <param name="Writer">The format.</param>
/// <param name="Edits">The Edits it writes.</param>
public sealed record WriterAssignment(IWriter Writer, IReadOnlyList<AppliedEdit> Edits);

/// <summary>Which writer writes each Edit.</summary>
/// <param name="Assignments">Writers with Edits, in preset order.</param>
/// <param name="Unexpressed">Edits no writer in the preset can express, or whose record is missing.</param>
public sealed record ExportPlan(IReadOnlyList<WriterAssignment> Assignments, IReadOnlyList<AppliedEdit> Unexpressed)
{
    /// <param name="edits">The project's Edits.</param>
    /// <param name="writers">The preset's writers, most preferred first.</param>
    /// <param name="records">The records the Edits target.</param>
    public static ExportPlan Make(IEnumerable<AppliedEdit> edits, IReadOnlyList<IWriter> writers, IReadOnlyDictionary<FormKey, IRecordContext> records)
    {
        var assigned = writers.ToDictionary(w => w, _ => new List<AppliedEdit>());
        var unexpressed = new List<AppliedEdit>();
        var all = edits.ToList();
        var chosen = new Dictionary<AppliedEdit, IWriter?>(ReferenceEqualityComparer.Instance);
        foreach (var group in all.GroupBy(Together))
        {
            var writer = records.TryGetValue(group.First().Edit.Target, out var record)
                ? writers.FirstOrDefault(w => group.All(e => Untrusted.Try(() => w.CanExpress(e.Edit, record) ? w : null) is not null))
                : null;
            foreach (var edit in group)
            {
                chosen[edit] = writer;
            }
        }
        foreach (var edit in all)
        {
            (chosen[edit] is { } writer ? assigned[writer] : unexpressed).Add(edit);
        }
        return new ExportPlan([.. writers.Where(w => assigned[w].Count > 0).Select(w => new WriterAssignment(w, assigned[w]))], unexpressed);
    }

    // one writer must hold all of a record's name Edits, or two formats each write a different name
    private static object Together(AppliedEdit edit) =>
        edit.Edit is SetName or AddNameTag ? (edit.Edit.Target, nameof(SetName)) : edit;

    /// <summary>The writers a preset names, in its order; IDs with no writer are skipped.</summary>
    public static IReadOnlyList<IWriter> WritersFor(ExportPreset preset, IEnumerable<IWriter> available)
    {
        var byId = available.GroupBy(w => w.Info.Id).ToDictionary(g => g.Key, g => g.First());
        return [.. preset.WriterIds.Select(byId.GetValueOrDefault).OfType<IWriter>()];
    }
}
