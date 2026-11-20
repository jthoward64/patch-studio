// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Immutable;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Patching;

/// <summary>What a project's steps do to each record they apply to, and the Edits on each record those come to.</summary>
/// <param name="Outcomes">Each record's outcome, by record.</param>
/// <param name="EditsOn">The Edits on each record: those of the outcomes targeting it, in the outcomes' order.</param>
/// <param name="Traits">The Traits in force on each record with any.</param>
/// <param name="Dismissed">The suppressed suggestions of each record with any.</param>
/// <param name="Troubled">The records whose outcomes have problems.</param>
/// <param name="Sources">The records whose Edits target another record, by that record.</param>
internal sealed record ReplayState(
    ImmutableDictionary<FormKey, RecordOutcome> Outcomes, EditsByRecord EditsOn, ImmutableDictionary<FormKey, IReadOnlyDictionary<string, string?>> Traits,
    ImmutableDictionary<FormKey, IReadOnlySet<string>> Dismissed, ImmutableHashSet<FormKey> Troubled, ImmutableDictionary<FormKey, ImmutableHashSet<FormKey>> Sources)
{
    public static readonly ReplayState None = new([], EditsByRecord.None, [], [], [], []);

    /// <summary>The outcomes in their order.</summary>
    public IEnumerable<RecordOutcome> Ordered => Outcomes.Values.OrderBy(o => o.Order);

    /// <summary>This state with records' outcomes replaced.</summary>
    /// <param name="changes">The records' new outcomes; null for one no step applies to any more.</param>
    /// <returns>The new state, and the records whose outcome or Edits changed.</returns>
    public (ReplayState State, IReadOnlySet<FormKey> Changed) With(IReadOnlyDictionary<FormKey, RecordOutcome?> changes)
    {
        var (outcomes, traits, dismissed, troubled, sources) = (Outcomes.ToBuilder(), Traits.ToBuilder(), Dismissed.ToBuilder(), Troubled.ToBuilder(), Sources.ToBuilder());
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
            Set(dismissed, key, outcome is { Suppressed.Count: > 0 } ? outcome.Suppressed : null);
            if (outcome is { Problems.Count: > 0 })
            {
                troubled.Add(key);
            }
            else
            {
                troubled.Remove(key);
            }
        }
        var lists = EditsOn.Lists.ToBuilder();
        foreach (var target in targets)
        {
            var from = sources.GetValueOrDefault(target);
            if (from is { IsEmpty: true })
            {
                sources.Remove(target);
                from = null;
            }
            var list = from is null
                ? outcomes.GetValueOrDefault(target) is { } own ? Own(own) : null
                : [.. from.Add(target).Select(outcomes.GetValueOrDefault).OfType<RecordOutcome>().OrderBy(o => o.Order).SelectMany(o => o.Edits.Where(e => e.Edit.Target == target))];
            Set(lists, target, list is { Count: > 0 } ? list : null);
        }
        targets.UnionWith(changes.Keys);
        return (new ReplayState(outcomes.ToImmutable(), new EditsByRecord(lists.ToImmutable()), traits.ToImmutable(), dismissed.ToImmutable(), troubled.ToImmutable(), sources.ToImmutable()), targets);

        void Target(RecordOutcome outcome, Action<FormKey, FormKey> other)
        {
            var key = outcome.Record.FormKey;
            targets.Add(key);
            foreach (var target in outcome.Edits.Select(e => e.Edit.Target).Where(t => t != key).Distinct())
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
