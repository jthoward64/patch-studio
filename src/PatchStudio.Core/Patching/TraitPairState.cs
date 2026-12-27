// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Layout;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>
/// What each selected record holds in a pair's two slots, and what picking for one of them records: each record keeps
/// what its other slot holds, and a record a pick leaves as it is gets no action.
/// </summary>
public sealed class TraitPairState
{
    private readonly Func<string, TraitState?> _state;
    private readonly Dictionary<FormKey, (string? First, string? Second)> _held = [];
    private readonly Dictionary<string, string> _toFirst = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, string> _toSecond = [with(StringComparer.Ordinal)];
    private readonly List<TraitState> _removableFirst;
    private readonly List<TraitState> _removableSecond;

    /// <param name="pair">The layout's pair.</param>
    /// <param name="state">The selection's state of a Trait, by the name the pair gives; null for one that applies to none of the records.</param>
    public TraitPairState(TraitPair pair, Func<string, TraitState?> state)
    {
        _state = state;
        foreach (var option in pair.Options.Where(o => state(o.FirstSlot) is not null && state(o.SecondSlot) is not null))
        {
            _toFirst[option.SecondSlot] = option.FirstSlot;
            _toSecond[option.FirstSlot] = option.SecondSlot;
        }
        var first = States(pair.First);
        var second = States(pair.Second);
        // Traits that apply to the same records usually share one list of them
        foreach (var record in first.Concat(second).Select(s => s.State.Records).Distinct(ReferenceEqualityComparer.Instance).Cast<IEnumerable<FormKey>>().SelectMany(r => r))
        {
            _held.TryAdd(record, default);
        }
        foreach (var (name, held) in first)
        {
            foreach (var record in held.PresentOn.Where(r => _held[r].First is null))
            {
                _held[record] = (name, null);
            }
        }
        foreach (var (name, held) in second)
        {
            foreach (var record in held.PresentOn.Where(r => _held[r].Second is null))
            {
                _held[record] = (_held[record].First, name);
            }
        }
        _removableFirst = [.. first.Select(s => s.State).Where(s => s.CanRemove)];
        _removableSecond = [.. second.Select(s => s.State).Where(s => s.CanRemove)];
    }

    /// <summary>Whether any record holds something in the first slot, without which the second cannot be filled.</summary>
    public bool HasFirst => _held.Values.Any(h => h.First is not null);

    /// <summary>Whether every record holds something in both slots that can go in the other.</summary>
    public bool CanSwap =>
        _held.Count > 0 && _held.Values.All(h => h is { First: { } first, Second: { } second } && _toSecond.ContainsKey(first) && _toFirst.ContainsKey(second));

    /// <summary>The actions putting a Trait in every record's first slot; one the second slot holds already moves up from it.</summary>
    /// <param name="trait">The Trait picked; null to empty the slot, which moves the second slot's up.</param>
    public IReadOnlyList<ProjectAction> PickFirst(string? trait) => Plan(held =>
    {
        var raised = held.Second is { } second ? _toFirst.GetValueOrDefault(second) : null;
        return held.First == trait ? held
            : trait is null ? (raised, null)
            : (trait, raised == trait ? null : held.Second);
    });

    /// <summary>The actions putting a Trait in the second slot of every record whose first is set.</summary>
    /// <param name="trait">The Trait picked; null to empty the slot.</param>
    public IReadOnlyList<ProjectAction> PickSecond(string? trait) => Plan(held => held.First is null ? held : (held.First, trait));

    /// <summary>The actions swapping each record's two slots; none unless <see cref="CanSwap"/>.</summary>
    public IReadOnlyList<ProjectAction> Swap() => CanSwap ? Plan(held => (_toFirst[held.Second!], _toSecond[held.First!])) : [];

    private List<(string Name, TraitState State)> States(TraitSelect select) =>
        [.. select.Traits.Select(t => (Name: t, State: _state(t))).Where(s => s.State is not null).Select(s => (s.Name, s.State!))];

    private List<ProjectAction> Plan(Func<(string? First, string? Second), (string? First, string? Second)> wanted)
    {
        var removes = new Dictionary<TraitState, List<FormKey>>();
        var applies = new Dictionary<TraitState, List<FormKey>>();
        static void Add(Dictionary<TraitState, List<FormKey>> into, TraitState trait, FormKey record) =>
            (into.TryGetValue(trait, out var records) ? records : into[trait] = []).Add(record);
        void Fill(string? trait, List<TraitState> removable, FormKey record)
        {
            if (trait is not null && _state(trait) is { } apply)
            {
                Add(applies, apply, record);
                return;
            }
            foreach (var old in removable.Where(s => s.AppliedOn.Contains(record) || (s.Carried && s.PresentOn.Contains(record))))
            {
                Add(removes, old, record);
            }
        }
        foreach (var (record, held) in _held)
        {
            var (first, second) = wanted(held);
            if (first != held.First)
            {
                Fill(first, _removableFirst, record);
            }
            if (second != held.Second)
            {
                Fill(second, _removableSecond, record);
            }
            // a second slot the plugin gave goes with an applied first, so it is kept by applying it
            else if (first != held.First && second is not null && _state(second) is { } kept && !kept.AppliedOn.Contains(record))
            {
                Add(applies, kept, record);
            }
        }
        return
        [
            .. removes.Select(r => (ProjectAction)new RemoveTrait(r.Key.Trait.QualifiedName, r.Value)),
            .. applies.Select(a => (ProjectAction)new ApplyTrait(a.Key.Trait.QualifiedName, a.Value)),
        ];
    }
}
