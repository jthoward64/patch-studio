// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>What a project's actions come to: each record's Edits and Traits, and what no longer resolves.</summary>
public sealed class ReplayResult
{
    private readonly Lazy<IReadOnlyList<AppliedEdit>> _edits;
    private readonly Lazy<IReadOnlyDictionary<Rule, IReadOnlyList<FormKey>>> _matched;

    internal ReplayResult(
        ReplayState state, IReadOnlyList<Rule> rules, IReadOnlyList<Problem> problems, IReadOnlyDictionary<FormKey, FlagKind> flags, IReadOnlySet<FormKey>? changed)
    {
        (State, Rules, Problems, Flags, Changed) = (state, rules, problems, flags, changed);
        _edits = new(() => [.. state.Ordered.SelectMany(o => o.Edits)]);
        _matched = new(() => Matches(state));
    }

    /// <summary>No Edits, Traits or problems.</summary>
    public static ReplayResult None { get; } = new(ReplayState.None, [], [], new Dictionary<FormKey, FlagKind>(), null);

    /// <summary>The project's rules the actions leave, in the order they apply.</summary>
    public IReadOnlyList<Rule> Rules { get; }

    /// <summary>Every Edit, record by record, each record's in the order its steps apply them.</summary>
    public IReadOnlyList<AppliedEdit> Edits => _edits.Value;

    /// <summary>The Edits on each record, a new lookup for each result.</summary>
    public ILookup<FormKey, AppliedEdit> EditsOn => State.EditsOn;

    /// <summary>The Traits applied to each record, by qualified name, with the Recipe that applied each.</summary>
    public IReadOnlyDictionary<FormKey, IReadOnlyDictionary<string, string?>> Traits => State.Traits;

    /// <summary>Traits or records the installed patchers and modlist no longer provide, and rules naming nothing.</summary>
    public IReadOnlyList<Problem> Problems { get; }

    /// <summary>The suggested Traits the user dismissed, per record.</summary>
    public IReadOnlyDictionary<FormKey, IReadOnlySet<string>> Dismissed => State.Dismissed;

    /// <summary>The flagged records' flags.</summary>
    public IReadOnlyDictionary<FormKey, FlagKind> Flags { get; }

    /// <summary>The records each of the project's rules that tests more than which record it is matched; one naming records is left out.</summary>
    public IReadOnlyDictionary<Rule, IReadOnlyList<FormKey>> Matched => _matched.Value;

    /// <summary>The records whose Edits, Traits, dismissed suggestions or flag, or what runtime frameworks make of them, may differ from the result before;
    /// null when any may.</summary>
    public IReadOnlySet<FormKey>? Changed { get; }

    internal ReplayState State { get; }

    /// <summary>The Traits dismissed for a record.</summary>
    public IReadOnlySet<string> DismissedFor(FormKey record) => Dismissed.GetValueOrDefault(record) ?? new HashSet<string>();

    /// <summary>This result with any record possibly changed.</summary>
    internal ReplayResult Everywhere() => Changed is null ? this : new(State, Rules, Problems, Flags, null);

    /// <summary>This result with more problems after its own.</summary>
    internal ReplayResult With(IReadOnlyList<Problem> problems) => problems.Count == 0 ? this : new(State, Rules, [.. Problems, .. problems], Flags, Changed);

    private static Dictionary<Rule, IReadOnlyList<FormKey>> Matches(ReplayState state)
    {
        var matched = new Dictionary<Rule, List<FormKey>>();
        foreach (var outcome in state.Ordered)
        {
            foreach (var step in outcome.Applied.Where(s => s.Match is not null))
            {
                if (!matched.TryGetValue(step.Rule, out var records))
                {
                    matched[step.Rule] = records = [];
                }
                records.Add(outcome.Record.FormKey);
            }
        }
        return matched.ToDictionary(m => m.Key, m => (IReadOnlyList<FormKey>)m.Value);
    }
}
