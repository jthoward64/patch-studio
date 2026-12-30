// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;

namespace PatchStudio.Patchers.Health;

/// <summary>Plugins winning leveled lists, containers or NPC inventories that two or more plugins override, without what the others add or take out,
/// while the project has no Merged Lists layer.</summary>
internal sealed class MergedListsCheck : IHealthCheck
{
    private static readonly WinnerFindings Findings =
        new(GeneratorKind.MergedLists, "ListsUnmerged", Strings.CheckMergesLayered, Strings.CheckMergesOk, Strings.CheckMergesFound);

    public HealthCheckInfo Info { get; } = new("merges", Strings.CheckMergesName, Strings.CheckMergesDescription);

    public bool Live => true;

    public HealthResult Run(HealthAsk ask) => Findings.Run(
        ask, () => ask.Modlist.MergedLists(), m => m.Winner, m => new RecordSubject(m.Record, m.RecordType),
        (winner, lists) => Strings.FormatListsUnmerged(winner.FileName.String, lists.Count), Details);

    private static IEnumerable<SubjectDetail> Details(MergedList list, RecordSubject record) =>
        list.Added.Count + list.Removed.Count == 0
            ? [new EntriesDiffer(record)]
            : [.. list.Added.Select(e => new EntryDropped(record, e.Form, e.Plugin)), .. list.Removed.Select(e => new EntryKept(record, e.Form, e.Plugin))];
}
