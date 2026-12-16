// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Immutable;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Patching;

/// <summary>What a project's steps do to each record they apply to, and the Edits on each record those come to.</summary>
/// <param name="Outcomes">Each record's outcome, by record.</param>
/// <param name="EditsOn">The Edits on each record: those of the outcomes targeting it, in the outcomes' order.</param>
/// <param name="Traits">The Traits in force on each record with any.</param>
/// <param name="Troubled">The records whose outcomes have problems.</param>
/// <param name="Sources">The records whose Edits or written Edits target another record, by that record.</param>
internal sealed record ReplayState(
    ImmutableDictionary<FormKey, RecordOutcome> Outcomes, EditsByRecord EditsOn, ImmutableDictionary<FormKey, IReadOnlyDictionary<string, string?>> Traits,
    ImmutableHashSet<FormKey> Troubled, ImmutableDictionary<FormKey, ImmutableHashSet<FormKey>> Sources)
{
    public static readonly ReplayState None = new([], EditsByRecord.None, [], [], []);

    /// <summary>What each layer's steps assert on records, printed by layer and record type.</summary>
    public PendingPrints Prints { get; private init; } = PendingPrints.None;

    /// <summary>The written Edits on each record: those of <see cref="RecordOutcome.Written"/> targeting it, in the outcomes' order.</summary>
    public ImmutableDictionary<FormKey, IReadOnlyList<(Projects.RuleLayer Layer, AppliedEdit Edit)>> WrittenOn { get; private init; } = [];

    /// <summary>The records whose outcomes have <see cref="RecordOutcome.Crossings"/>.</summary>
    public ImmutableHashSet<FormKey> Crossing { get; private init; } = [];

    /// <summary>The outcomes in their order.</summary>
    /// <param name="positions">Each step's position now.</param>
    public IEnumerable<RecordOutcome> Ordered(IReadOnlyDictionary<ReplayStep, int> positions) => Outcomes.Values.OrderBy(o => o.Order, RecordOrder.By(positions));

    /// <summary>This state with records' outcomes replaced.</summary>
    /// <param name="changes">The records' new outcomes; null for one no step applies to any more.</param>
    /// <param name="positions">Each step's position now.</param>
    /// <param name="typeOf">The type of a record that Edits target; null when it cannot be told.</param>
    /// <returns>The new state, and the records whose outcome or Edits changed.</returns>
    public (ReplayState State, IReadOnlySet<FormKey> Changed) With(
        IReadOnlyDictionary<FormKey, RecordOutcome?> changes, IReadOnlyDictionary<ReplayStep, int> positions, Func<FormKey, string?> typeOf)
    {
        var (outcomes, traits, troubled, sources, crossing) = (Outcomes.ToBuilder(), Traits.ToBuilder(), Troubled.ToBuilder(), Sources.ToBuilder(), Crossing.ToBuilder());
        var targets = new HashSet<FormKey>();
        foreach (var (key, outcome) in changes)
        {
            if (Outcomes.GetValueOrDefault(key) is { } old)
            {
                Target(old, (target, source) => sources[target] = sources[target].Remove(source));
            }
            if (outcome is null)
            {
                outcomes.Remove(key);
            }
            else
            {
                outcomes[key] = outcome;
                Target(outcome, (target, source) => sources[target] = sources.GetValueOrDefault(target, []).Add(source));
            }
            Set(traits, key, outcome is { Traits.Count: > 0 } ? outcome.Traits : null);
            if (outcome is { Problems.Count: > 0 })
            {
                troubled.Add(key);
            }
            else
            {
                troubled.Remove(key);
            }
            if (outcome is { Crossings.Count: > 0 })
            {
                crossing.Add(key);
            }
            else
            {
                crossing.Remove(key);
            }
        }
        var (lists, written) = (EditsOn.Lists.ToBuilder(), WrittenOn.ToBuilder());
        var writtenChanged = false;
        foreach (var target in targets)
        {
            var from = sources.GetValueOrDefault(target);
            if (from is { IsEmpty: true })
            {
                sources.Remove(target);
                from = null;
            }
            List<RecordOutcome> on = from is null
                ? outcomes.GetValueOrDefault(target) is { } own ? [own] : []
                : [.. from.Add(target).Select(outcomes.GetValueOrDefault).OfType<RecordOutcome>().OrderBy(o => o.Order, RecordOrder.By(positions))];
            var list = from is null ? on is [var only] ? Own(only) : null : [.. on.SelectMany(o => o.Edits.Where(e => e.Edit.Target == target))];
            Set(lists, target, list is { Count: > 0 } ? list : null);
            List<(Projects.RuleLayer Layer, AppliedEdit Edit)> writes = [.. on.SelectMany(o => o.Written.Where(w => w.Edit.Edit.Target == target))];
            if (writes.Count > 0 || written.ContainsKey(target))
            {
                Set(written, target, writes.Count > 0 ? writes : null);
                writtenChanged = true;
            }
        }
        targets.UnionWith(changes.Keys);
        var after = outcomes.ToImmutable();
        return (
            new ReplayState(after, new EditsByRecord(lists.ToImmutable()), traits.ToImmutable(), troubled.ToImmutable(), sources.ToImmutable())
            {
                Prints = Prints.Then(Outcomes, after, [.. changes.Keys], typeOf),
                Crossing = crossing.ToImmutable(),
                WrittenOn = writtenChanged ? written.ToImmutable() : WrittenOn,
            },
            targets);

        void Target(RecordOutcome outcome, Action<FormKey, FormKey> other)
        {
            var key = outcome.Record.FormKey;
            targets.Add(key);
            foreach (var target in outcome.Edits.Concat(outcome.Written.Select(w => w.Edit)).Select(e => e.Edit.Target).Where(t => t != key).Distinct())
            {
                targets.Add(target);
                other(target, key);
            }
        }
    }

    // a record's own Edits, the list itself when it targets nothing else
    private static IReadOnlyList<AppliedEdit> Own(RecordOutcome outcome)
    {
        var key = outcome.Record.FormKey;
        return outcome.Edits.All(e => e.Edit.Target == key) ? outcome.Edits : [.. outcome.Edits.Where(e => e.Edit.Target == key)];
    }

    private static void Set<T>(ImmutableDictionary<FormKey, T>.Builder map, FormKey key, T? value)
        where T : class
    {
        if (value is null)
        {
            map.Remove(key);
        }
        else
        {
            map[key] = value;
        }
    }
}
