// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>What the user asks to change on the selected records; null or empty parts change nothing.</summary>
/// <param name="Name">A new name.</param>
/// <param name="Prefix">A tag before the name.</param>
/// <param name="Suffix">A tag after the name.</param>
/// <param name="Fields">Fields to set.</param>
public sealed record EditRequest(string? Name, string? Prefix, string? Suffix, IReadOnlyDictionary<RecordField, double> Fields);

/// <param name="Actions">One manual Edit action per Edit some writer can express.</param>
/// <param name="Skipped">Edits left out because no installed writer can express them on that record.</param>
public sealed record ManualEditStep(IReadOnlyList<ProjectAction> Actions, int Skipped);

public static class ManualEdits
{
    /// <param name="records">The selected records.</param>
    /// <param name="request">The changes.</param>
    /// <param name="writers">The installed writers.</param>
    public static ManualEditStep For(IReadOnlyList<IRecordContext> records, EditRequest request, IReadOnlyList<IWriter> writers)
    {
        var actions = new List<ProjectAction>();
        var skipped = 0;
        foreach (var record in records)
        {
            foreach (var edit in Edits(record.FormKey, request))
            {
                if (writers.Any(w => Untrusted.Try(() => w.CanExpress(edit, record) ? w : null) is not null))
                {
                    actions.Add(new AddManualEdit(edit));
                }
                else
                {
                    skipped++;
                }
            }
        }
        return new ManualEditStep(actions, skipped);
    }

    /// <summary>Takes back every manual Edit on the records.</summary>
    public static IReadOnlyList<ProjectAction> Clear(ReplayResult replay, IReadOnlySet<FormKey> records) =>
        [.. replay.Edits.Where(e => e.Origin is ManualOrigin && records.Contains(e.Edit.Target)).Select(e => new RemoveManualEdit(e.Edit))];

    private static IEnumerable<Edit> Edits(FormKey record, EditRequest request)
    {
        if (request.Name is { Length: > 0 } name)
        {
            yield return new SetName(record, name);
        }
        if (request.Prefix is { Length: > 0 } prefix)
        {
            yield return new AddNameTag(record, NameTagPosition.Prefix, prefix);
        }
        if (request.Suffix is { Length: > 0 } suffix)
        {
            yield return new AddNameTag(record, NameTagPosition.Suffix, suffix);
        }
        foreach (var (field, value) in request.Fields)
        {
            yield return new SetField(record, field, value);
        }
    }
}
