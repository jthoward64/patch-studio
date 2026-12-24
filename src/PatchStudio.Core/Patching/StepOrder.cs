// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Patching;

/// <summary>The Edits of records' outcomes, those several outcomes make on one record in the order of the steps making them, those of one step in the
/// outcomes' order.</summary>
internal static class StepOrder
{
    /// <summary>The outcomes' Edits on the record.</summary>
    /// <param name="outcomes">The outcomes in their order.</param>
    /// <param name="target">The record.</param>
    /// <param name="positions">Each step's position.</param>
    public static IEnumerable<AppliedEdit> On(IEnumerable<RecordOutcome> outcomes, FormKey target, IReadOnlyDictionary<ReplayStep, int> positions) =>
        outcomes.SelectMany(o => o.Edits.Zip(o.EditSteps)).Where(e => e.First.Edit.Target == target).OrderBy(e => positions[e.Second]).Select(e => e.First);

    /// <summary>The outcomes' written Edits on the record.</summary>
    /// <param name="outcomes">The outcomes in their order.</param>
    /// <param name="target">The record.</param>
    /// <param name="positions">Each step's position.</param>
    public static IEnumerable<(Projects.RuleLayer Layer, AppliedEdit Edit)> WrittenOn(
        IEnumerable<RecordOutcome> outcomes, FormKey target, IReadOnlyDictionary<ReplayStep, int> positions) =>
        outcomes.SelectMany(o => o.Written.Zip(o.WrittenSteps)).Where(w => w.First.Edit.Edit.Target == target).OrderBy(w => positions[w.Second]).Select(w => w.First);

    /// <summary>Every Edit, outcome by outcome, but those on a shared record trading places among themselves.</summary>
    /// <param name="outcomes">The outcomes in their order.</param>
    /// <param name="shared">Whether outcomes of other records make Edits on the record.</param>
    /// <param name="positions">Each step's position.</param>
    public static IReadOnlyList<AppliedEdit> All(IEnumerable<RecordOutcome> outcomes, Func<FormKey, bool> shared, IReadOnlyDictionary<ReplayStep, int> positions) =>
        Arranged(outcomes.SelectMany(o => o.Edits.Zip(o.EditSteps)), e => e.Edit.Target, shared, positions);

    /// <summary>As <see cref="All"/>, of the written Edits.</summary>
    /// <param name="outcomes">The outcomes in their order.</param>
    /// <param name="shared">Whether outcomes of other records make Edits on the record.</param>
    /// <param name="positions">Each step's position.</param>
    public static IReadOnlyList<(Projects.RuleLayer Layer, AppliedEdit Edit)> AllWritten(
        IEnumerable<RecordOutcome> outcomes, Func<FormKey, bool> shared, IReadOnlyDictionary<ReplayStep, int> positions) =>
        Arranged(outcomes.SelectMany(o => o.Written.Zip(o.WrittenSteps)), w => w.Edit.Edit.Target, shared, positions);

    private static List<T> Arranged<T>(
        IEnumerable<(T Edit, ReplayStep Step)> edits, Func<T, FormKey> target, Func<FormKey, bool> shared, IReadOnlyDictionary<ReplayStep, int> positions)
    {
        List<(T Edit, ReplayStep Step)> made = [.. edits];
        var next = made.Where(e => shared(target(e.Edit))).GroupBy(e => target(e.Edit))
            .ToDictionary(g => g.Key, g => new Queue<T>(g.OrderBy(e => positions[e.Step]).Select(e => e.Edit)));
        return [.. made.Select(e => next.TryGetValue(target(e.Edit), out var on) ? on.Dequeue() : e.Edit)];
    }
}
