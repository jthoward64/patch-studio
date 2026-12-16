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
    private readonly Lazy<IReadOnlyList<(RuleLayer Layer, AppliedEdit Edit)>> _written;
    private readonly Lazy<ILookup<string, AppliedEdit>> _byLayer;
    private readonly Lazy<IReadOnlyDictionary<Rule, IReadOnlyList<FormKey>>> _matched;

    internal ReplayResult(
        ReplayState state, IReadOnlyList<Rule> rules, IReadOnlyList<Problem> problems, IReadOnlyDictionary<FormKey, FlagKind> flags, IReadOnlySet<FormKey>? changed,
        IReadOnlyDictionary<ReplayStep, int> positions, IReadOnlyDictionary<FormKey, IReadOnlySet<string>>? dismissed = null)
    {
        (State, Rules, Problems, Flags, Changed, Positions) = (state, rules, problems, flags, changed, positions);
        Dismissed = dismissed ?? new Dictionary<FormKey, IReadOnlySet<string>>();
        _edits = new(() => [.. state.Ordered(positions).SelectMany(o => o.Edits)]);
        _written = new(() => [.. state.Outcomes.Values.Where(o => o.Written.Count > 0).OrderBy(o => o.Order, RecordOrder.By(positions)).SelectMany(o => o.Written)]);
        AllOn = state.WrittenOn.IsEmpty ? state.EditsOn : new AllEditsOn(state.EditsOn, state.WrittenOn);
        _byLayer = new(() => All.Where(e => e.Origin.Own()?.Layer is not null).ToLookup(e => e.Origin.Own()!.Layer!, StringComparer.Ordinal));
        _matched = new(() => Matches(state, positions));
    }

    /// <summary>No Edits, Traits or problems.</summary>
    public static ReplayResult None { get; } = new(ReplayState.None, [], [], new Dictionary<FormKey, FlagKind>(), null, new Dictionary<ReplayStep, int>());

    /// <summary>The project's rules the actions leave, in the order they apply.</summary>
    public IReadOnlyList<Rule> Rules { get; }

    /// <summary>Every Edit, record by record, each record's in the order its steps apply them.</summary>
    public IReadOnlyList<AppliedEdit> Edits => _edits.Value;

    /// <summary>The Edits on each record, a new lookup for each result.</summary>
    public ILookup<FormKey, AppliedEdit> EditsOn => State.EditsOn;

    /// <summary>The Edits of layers frameworks apply in game rather than plugins, each with its layer, record by record in the order the steps apply them.</summary>
    /// <remarks>Neither <see cref="Edits"/> nor the filters of the project's rules see them; the frameworks apply them after every plugin.</remarks>
    public IReadOnlyList<(RuleLayer Layer, AppliedEdit Edit)> Written => _written.Value;

    /// <summary>The Edits of <see cref="Written"/> on each record, in the order the steps apply them; the same map while none of them changes.</summary>
    public IReadOnlyDictionary<FormKey, IReadOnlyList<(RuleLayer Layer, AppliedEdit Edit)>> WrittenOn => State.WrittenOn;

    /// <summary>Every Edit of the project's, whichever applies it: <see cref="Edits"/>, then those of <see cref="Written"/>.</summary>
    public IEnumerable<AppliedEdit> All => Edits.Concat(Written.Select(w => w.Edit));

    /// <summary>The Edits of <see cref="All"/> on each record, a plugin's before those frameworks apply.</summary>
    public ILookup<FormKey, AppliedEdit> AllOn { get; }

    /// <summary>The Edits of <see cref="All"/> by the ID of the layer whose rule makes them.</summary>
    public ILookup<string, AppliedEdit> ByLayer => _byLayer.Value;

    /// <summary>The Traits applied to each record, by qualified name, with the Recipe that applied each.</summary>
    public IReadOnlyDictionary<FormKey, IReadOnlyDictionary<string, string?>> Traits => State.Traits;

    /// <summary>Traits or records the installed patchers and modlist no longer provide, and rules naming nothing.</summary>
    public IReadOnlyList<Problem> Problems { get; }

    /// <summary>The suggested Traits the user dismissed, per record.</summary>
    public IReadOnlyDictionary<FormKey, IReadOnlySet<string>> Dismissed { get; }

    /// <summary>The flagged records' flags.</summary>
    public IReadOnlyDictionary<FormKey, FlagKind> Flags { get; }

    /// <summary>The records each of the project's rules that tests more than which record it is matched; one naming records is left out.</summary>
    public IReadOnlyDictionary<Rule, IReadOnlyList<FormKey>> Matched => _matched.Value;

    /// <summary>The records whose Edits, Traits, dismissed suggestions or flag, or what runtime frameworks make of them, may differ from the result before;
    /// null when any may.</summary>
    public IReadOnlySet<FormKey>? Changed { get; }

    internal ReplayState State { get; }

    /// <summary>Each step's position when the result was made.</summary>
    internal IReadOnlyDictionary<ReplayStep, int> Positions { get; }

    /// <summary>What each layer's steps assert on records, printed by layer and record type.</summary>
    internal LayerPrints LayerPrints => State.Prints.Value;

    /// <summary>The Traits dismissed for a record.</summary>
    public IReadOnlySet<string> DismissedFor(FormKey record) => Dismissed.GetValueOrDefault(record) ?? new HashSet<string>();

    /// <summary>This result with any record possibly changed.</summary>
    internal ReplayResult Everywhere() => Changed is null ? this : new(State, Rules, Problems, Flags, null, Positions, Dismissed);

    /// <summary>This result with more problems after its own.</summary>
    internal ReplayResult With(IReadOnlyList<Problem> problems) => problems.Count == 0 ? this : new(State, Rules, [.. Problems, .. problems], Flags, Changed, Positions, Dismissed);

    /// <summary>This result with the project's dismissals, the records whose dismissals differ from the result before among those changed.</summary>
    internal ReplayResult With(IReadOnlyDictionary<FormKey, IReadOnlySet<string>> dismissed, ReplayResult before) => new(
        State, Rules, Problems, Flags,
        Changed?.Union(dismissed.Keys.Union(before.Dismissed.Keys).Where(k => !before.DismissedFor(k).SetEquals(dismissed.GetValueOrDefault(k) ?? new HashSet<string>()))).ToHashSet(),
        Positions, dismissed);

    private static Dictionary<Rule, IReadOnlyList<FormKey>> Matches(ReplayState state, IReadOnlyDictionary<ReplayStep, int> positions)
    {
        var matched = new Dictionary<Rule, List<FormKey>>();
        foreach (var outcome in state.Ordered(positions))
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
