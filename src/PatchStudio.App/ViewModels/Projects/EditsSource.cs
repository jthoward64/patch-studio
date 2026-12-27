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
    /// <summary>What the Edits are of: the records' form keys, or the layer's ID.</summary>
    public IReadOnlyList<object> Subjects { get; private init; } = [];

    /// <summary>A Traits tab's records' Edits, whatever their types: the project's own, then those frameworks make in game.</summary>
    public static EditsSource Of(TraitsTarget target) => Of([.. target.Picked.Select(r => (r.Kind, r.Record, r.Name is { Length: > 0 } name ? name : Traits.LinkChoice.Of(r.Record)))]);

    /// <summary>Records' Edits: the project's own, then those frameworks make in game.</summary>
    /// <param name="kind">Their type.</param>
    /// <param name="records">The records, with what to call each.</param>
    public static EditsSource Records(RecordKind kind, IReadOnlyList<(RecordSummary Record, string Name)> records) => Of([.. records.Select(r => (kind, r.Record, r.Name))]);

    private static EditsSource Of(IReadOnlyList<(RecordKind Kind, RecordSummary Record, string Name)> records) => new(records.Count > 0, (session, cancel) =>
    {
        var now = session.Now;
        var made = now.Replay.EditsOn;
        List<(RecordKind Kind, (RecordSummary, string, IReadOnlyList<AppliedEdit>) Record)> edits = [];
        foreach (var kind in records.GroupBy(r => r.Kind))
        {
            foreach (var ((_, summary, name), record) in kind.Zip(session.Contexts(kind.Key, kind.Select(r => r.Record))))
            {
                cancel.ThrowIfCancellationRequested();
                edits.Add((kind.Key, (summary, name, [.. made[record.FormKey], .. now.Baseline(record)])));
            }
        }
        return Rows(session, now, edits.GroupBy(e => e.Kind, e => e.Record));
    })
    { Subjects = [.. records.Select(r => (object)r.Record.FormKey)] };

    /// <summary>The Edits one layer makes, on records of every type.</summary>
    public static EditsSource Layer(string id) => new(true, (session, cancel) =>
    {
        var now = session.Now;
        var byRecord = now.Replay.ByLayer[id].GroupBy(e => e.Edit.Target).ToList();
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
        return Rows(session, now, edits.OrderBy(e => e.Record.Item2, StringComparer.CurrentCulture).GroupBy(e => e.Kind, e => e.Record));
    })
    { Subjects = [id] };

    private static List<EditRowViewModel> Rows(ProjectSession session, SessionSnapshot now, IEnumerable<IGrouping<RecordKind, (RecordSummary, string, IReadOnlyList<AppliedEdit> Edits)>> byKind)
    {
        List<IGrouping<RecordKind, (RecordSummary, string, IReadOnlyList<AppliedEdit> Edits)>> groups = [.. byKind];
        var forms = groups.SelectMany(g => g).SelectMany(r => r.Edits).Select(e => e.Edit.Change).ToList();
        var formName = FormNames.Of(session, Resources.ChangeText.Forms(forms));
        return [.. groups.SelectMany(g => EditRows.Of(g.Key, g, formName, session.Patchers.TraitName, session.Modlist.ModOf, now.Hand, id => now.Project.Layers.FirstOrDefault(l => l.Id == id)))];
    }
}
