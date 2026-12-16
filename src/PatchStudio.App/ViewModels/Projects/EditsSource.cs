// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Which Edits an Edits list shows.</summary>
/// <param name="HasRecords">Whether there are records to show Edits for, so that none showing means they have none.</param>
/// <param name="Read">Reads the rows from the project as it stands.</param>
internal sealed record EditsSource(bool HasRecords, Func<ProjectSession, CancellationToken, IReadOnlyList<EditRowViewModel>> Read)
{
    /// <summary>A Traits tab's records' Edits: the project's own, then those frameworks make in game.</summary>
    public static EditsSource Of(TraitsTarget target) => new(target.Rows.Count > 0, (session, cancel) =>
    {
        if (target is not { Kind: { } kind, Rows.Count: > 0 })
        {
            return [];
        }
        var hand = session.Hand;
        var made = hand.Replay.EditsOn;
        List<(RecordSummary, string, IReadOnlyList<AppliedEdit>)> edits = [];
        foreach (var (row, record) in target.Rows.Zip(session.Contexts(kind, target.Rows.Select(r => r.Record))))
        {
            cancel.ThrowIfCancellationRequested();
            edits.Add((row.Record, row.Name, [.. made[record.FormKey], .. session.Baseline(record)]));
        }
        return Rows(session, hand, edits.GroupBy(_ => kind));
    });

    /// <summary>The Edits one layer makes, on records of every type.</summary>
    public static EditsSource Layer(string id) => new(true, (session, cancel) =>
    {
        var hand = session.Hand;
        var byRecord = hand.Replay.ByLayer[id].GroupBy(e => e.Edit.Target).ToList();
        var kinds = FormKinds.Of(session, [.. byRecord.Select(g => g.Key)]);
        List<(RecordKind Kind, (RecordSummary, string, IReadOnlyList<AppliedEdit>) Record)> edits = [];
        foreach (var record in byRecord)
        {
            cancel.ThrowIfCancellationRequested();
            if (kinds.GetValueOrDefault(record.Key) is { } kind && session.Catalog(kind).Find(record.Key) is { } summary)
            {
                edits.Add((kind, (summary, Traits.LinkChoice.Of(summary), [.. record])));
            }
        }
        return Rows(session, hand, edits.OrderBy(e => e.Record.Item2, StringComparer.CurrentCulture).GroupBy(e => e.Kind, e => e.Record));
    });

    private static List<EditRowViewModel> Rows(ProjectSession session, HandEdits hand, IEnumerable<IGrouping<RecordKind, (RecordSummary, string, IReadOnlyList<AppliedEdit> Edits)>> byKind)
    {
        List<IGrouping<RecordKind, (RecordSummary, string, IReadOnlyList<AppliedEdit> Edits)>> groups = [.. byKind];
        var forms = groups.SelectMany(g => g).SelectMany(r => r.Edits).Select(e => e.Edit.Change).ToList();
        var formName = FormNames.Of(session, Resources.ChangeText.Forms(forms));
        return [.. groups.SelectMany(g => EditRows.Of(g.Key, g, formName, session.Patchers.TraitName, session.Modlist.ModOf, hand, HandLayer))];

        string? HandLayer(AppliedEdit edit) =>
            edit.Origin.Own() is { ByHand: true, Layer: { } id } && session.Project.Layers.FirstOrDefault(l => l.Id == id) is { Run: null } layer ? layer.Name : null;
    }
}
