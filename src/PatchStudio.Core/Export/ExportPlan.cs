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

/// <summary>A kind of Edit some format can write.</summary>
/// <param name="Type">The kind of Edit.</param>
/// <param name="Writers">The formats that can write some of its Edits, most preferred first.</param>
/// <param name="Chosen">The one the user chose to write them all; null when they are not exported.</param>
/// <param name="Count">How many of the project's Edits are of the kind.</param>
public sealed record FormatChoice(EditType Type, IReadOnlyList<IWriter> Writers, IWriter? Chosen, int Count);

/// <summary>Which writer writes each Edit.</summary>
/// <param name="Assignments">Writers with Edits, and the first that creates records when the project creates any, in preference order.</param>
/// <param name="Unexpressed">Edits no writer can express, or not the one chosen for their kind, or whose record is missing.</param>
/// <param name="NotExported">Edits of kinds the user chose no format for.</param>
/// <param name="Choices">The kinds of Edit some format can write, by record type; empty when writing without choices.</param>
public sealed record ExportPlan(
    IReadOnlyList<WriterAssignment> Assignments, IReadOnlyList<AppliedEdit> Unexpressed, IReadOnlyList<AppliedEdit> NotExported, IReadOnlyList<FormatChoice> Choices)
{
    /// <summary>The project's rules written as rules, their Edits no longer in <see cref="Assignments"/>.</summary>
    public IReadOnlyList<RuleAssignment> Rules { get; init; } = [];

    /// <summary>Why each Edit in <see cref="Unexpressed"/> is left out.</summary>
    public IReadOnlyDictionary<AppliedEdit, UnexpressedCause> Causes { get; init; } = new Dictionary<AppliedEdit, UnexpressedCause>();

    /// <summary>Why each of the project's filtered rules not in <see cref="Rules"/> is written record by record.</summary>
    public IReadOnlyList<Problem> Notes { get; init; } = [];

    /// <summary>Plugins the load order lacks that a plugin written from the plan needs as masters, for keywords of mods not installed.</summary>
    /// <remarks>Config files name such keywords harmlessly; a plugin missing a master does not load at all.</remarks>
    public IReadOnlyList<ModKey> MissingMasters(IModlistContext modlist) =>
    [
        .. Assignments.Where(a => a.Writer.Info.Id is EspWriter.Id or SpriggitWriter.Id)
            .SelectMany(a => a.Edits).Select(e => e.Edit.Change).OfType<AddKeyword>().Select(a => a.Keyword).OfType<KeywordForm>()
            .Select(k => k.FormKey.ModKey).Where(m => !modlist.IsActive(m)).Distinct(),
    ];

    /// <param name="edits">The project's Edits.</param>
    /// <param name="writers">The formats to write in, most preferred first.</param>
    /// <param name="records">The records the Edits target.</param>
    /// <param name="chosen">
    /// The writer ID chosen for each kind of Edit, which writes it alone; a kind not listed is not exported. Null to give each Edit to the
    /// first writer that can express it.
    /// </param>
    public static ExportPlan Make(
        IEnumerable<AppliedEdit> edits, IReadOnlyList<IWriter> writers, IReadOnlyDictionary<FormKey, IRecordContext> records,
        IReadOnlyDictionary<EditType, string>? chosen)
    {
        var all = edits.ToList();
        var writerOf = new Dictionary<AppliedEdit, IWriter?>(ReferenceEqualityComparer.Instance);
        var notExported = new HashSet<AppliedEdit>(ReferenceEqualityComparer.Instance);
        var choices = new List<FormatChoice>();
        var unwritable = new HashSet<AppliedEdit>(ReferenceEqualityComparer.Instance);
        var typed = all.Where(e => records.ContainsKey(e.Edit.Target)).Select(e => (Edit: e, Record: records[e.Edit.Target]));
        foreach (var type in typed.GroupBy(m => EditType.Of(m.Edit.Edit, m.Record)))
        {
            var capable = writers.Where(w => type.Any(m => Can(w, m.Edit, m.Record))).ToList();
            if (capable.Count == 0)
            {
                unwritable.UnionWith(type.Select(m => m.Edit));
            }
            var picked = chosen is null ? null : capable.FirstOrDefault(w => w.Info.Id == chosen.GetValueOrDefault(type.Key));
            if (chosen is not null && capable.Count > 0)
            {
                choices.Add(new FormatChoice(type.Key, capable, picked, type.Count()));
                if (picked is null)
                {
                    notExported.UnionWith(type.Select(m => m.Edit));
                    continue;
                }
            }
            foreach (var together in type.GroupBy(m => type.Key.Kind == EditType.Name ? m.Edit.Edit.Target : (object)m.Edit))
            {
                IEnumerable<IWriter> candidates = picked is null ? capable : [picked];
                var writer = candidates.FirstOrDefault(w => together.All(m => Can(w, m.Edit, m.Record)));
                foreach (var (edit, _) in together)
                {
                    writerOf[edit] = writer;
                }
            }
        }

        var assigned = writers.ToDictionary(w => w, _ => new List<AppliedEdit>());
        var unexpressed = new List<AppliedEdit>();
        foreach (var edit in all.Where(e => !notExported.Contains(e)))
        {
            (writerOf.GetValueOrDefault(edit) is { } writer ? assigned[writer] : unexpressed).Add(edit);
        }
        // every record the project creates is written, Edits on it or not
        var creator = records.Values.Any(r => r.Plugin == ProjectRecords.Plugin) ? writers.FirstOrDefault(w => w.Info.CreatesRecords) : null;
        return new ExportPlan(
            [.. writers.Where(w => assigned[w].Count > 0 || w == creator).Select(w => new WriterAssignment(w, assigned[w]))],
            unexpressed,
            [.. all.Where(notExported.Contains)],
            [.. choices.OrderBy(c => c.Type.RecordType, StringComparer.Ordinal).ThenBy(c => c.Type.Kind, StringComparer.Ordinal)])
        {
            Causes = unexpressed.ToDictionary<AppliedEdit, AppliedEdit, UnexpressedCause>(
                e => e,
                e => !records.ContainsKey(e.Edit.Target) ? UnexpressedCause.RecordMissing : unwritable.Contains(e) ? UnexpressedCause.NoFormat : UnexpressedCause.NotByFormat,
                ReferenceEqualityComparer.Instance),
        };
    }

    // a record the project creates exists only in a plugin a writer creates it in
    private static bool Can(IWriter writer, AppliedEdit edit, IRecordContext record) =>
        (writer.Info.CreatesRecords || !ProjectRecords.Names(edit.Edit)) && Untrusted.Try(() => writer.CanExpress(edit.Edit, record) ? writer : null) is not null;
}
