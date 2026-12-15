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

/// <summary>What an export writes with which writer.</summary>
/// <param name="Assignments">Each writer with the Edits it writes.</param>
/// <param name="Unexpressed">The Edits no writer writes, each with its cause in <see cref="Causes"/>.</param>
public sealed record ExportPlan(IReadOnlyList<WriterAssignment> Assignments, IReadOnlyList<AppliedEdit> Unexpressed)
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

    /// <summary>Each target's Edits written by its writer alone; every record the project creates is written by the target that creates records.</summary>
    /// <param name="targets">Each target's writer, null when it is not installed, with the Edits of its layers.</param>
    /// <param name="records">The records the Edits target.</param>
    public static ExportPlan For(IEnumerable<(IWriter? Writer, IReadOnlyList<AppliedEdit> Edits)> targets, IReadOnlyDictionary<FormKey, IRecordContext> records)
    {
        var assignments = new List<WriterAssignment>();
        var unexpressed = new List<AppliedEdit>();
        var causes = new Dictionary<AppliedEdit, UnexpressedCause>(ReferenceEqualityComparer.Instance);
        var creates = records.Values.Any(r => r.Plugin == ProjectRecords.Plugin);
        foreach (var (writer, edits) in targets)
        {
            var assigned = new List<AppliedEdit>();
            foreach (var edit in edits)
            {
                UnexpressedCause? cause = !records.TryGetValue(edit.Edit.Target, out var record) ? UnexpressedCause.RecordMissing
                    : writer is null ? UnexpressedCause.NoFormat
                    : !Can(writer, edit, record) ? UnexpressedCause.NotByFormat
                    : null;
                if (cause is { } why)
                {
                    unexpressed.Add(edit);
                    causes[edit] = why;
                }
                else
                {
                    assigned.Add(edit);
                }
            }
            if (writer is not null && (assigned.Count > 0 || (creates && writer.Info.CreatesRecords)))
            {
                assignments.Add(new WriterAssignment(writer, assigned));
            }
        }
        return new ExportPlan(assignments, unexpressed) { Causes = causes };
    }

    // a record the project creates exists only in a plugin a writer creates it in
    private static bool Can(IWriter writer, AppliedEdit edit, IRecordContext record) =>
        (writer.Info.CreatesRecords || !ProjectRecords.Names(edit.Edit)) && Untrusted.Try(() => writer.CanExpress(edit.Edit, record) ? writer : null) is not null;
}
