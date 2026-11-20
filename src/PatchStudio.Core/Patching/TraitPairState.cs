// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Layout;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>
/// What each selected record holds in a pair's two slots, and what picking from one of its lists records: each record
/// keeps its own order and its own tag from the other list, and a record a pick leaves as it is gets no action.
/// </summary>
public sealed class TraitPairState
{
    private readonly Func<string, TraitState?> _state;
    private readonly TraitState? _fallback;
    private readonly Dictionary<FormKey, (SlotOption? First, SlotOption? Second)> _held = [];

    /// <param name="first">The first list's options that apply to the records.</param>
    /// <param name="second">The second list's options that apply to the records.</param>
    /// <param name="state">The selection's state of a Trait, by the name a <see cref="SlotOption"/> gives.</param>
    /// <param name="fallback">Applied where a pick leaves a record's first slot empty.</param>
    public TraitPairState(IReadOnlyList<SlotOption> first, IReadOnlyList<SlotOption> second, Func<string, TraitState?> state, TraitState? fallback)
    {
        (First, Second, _state, _fallback) = (first, second, state, fallback);
        var all = first.Concat(second).ToList();
        foreach (var record in all.SelectMany(o => state(o.FirstSlot)?.Records ?? []).Distinct())
        {
            _held[record] = (all.FirstOrDefault(o => Has(o.FirstSlot, record)), all.FirstOrDefault(o => Has(o.SecondSlot, record)));
        }
    }

    /// <summary>The pair's options whose Traits apply to the records.</summary>
    /// <param name="pair">The layout's pair.</param>
    /// <param name="state">The selection's state of a Trait, by the name a <see cref="SlotOption"/> gives.</param>
    /// <param name="fallback">Applied where a pick leaves a record's first slot empty.</param>
    public static TraitPairState Of(TraitPair pair, Func<string, TraitState?> state, TraitState? fallback) =>
        new([.. pair.First.Where(o => state(o.FirstSlot) is not null)], [.. pair.Second.Where(o => state(o.FirstSlot) is not null)], state, fallback);

    /// <summary>The first list's options that apply to the records.</summary>
    public IReadOnlyList<SlotOption> First { get; }

    /// <summary>The second list's options that apply to the records.</summary>
    public IReadOnlyList<SlotOption> Second { get; }

    /// <summary>Whether every record holding a tag of the pair holds the second list's first.</summary>
    public bool Swapped => _held.Values.Where(h => h.First is not null).ToList() is { Count: > 0 } held && held.All(h => Second.Contains(h.First));

    /// <summary>Whether every record holds a tag in both slots, so each can have its order swapped.</summary>
    public bool CanSwap => _held.Count > 0 && _held.Values.All(h => h.First is not null && h.Second is not null);

    /// <summary>The list's tag the records hold, in either slot; null for none.</summary>
    /// <param name="second">Whether the list is the second.</param>
    /// <param name="mixed">Set when the records hold different ones.</param>
    public SlotOption? Value(bool second, out bool mixed)
    {
        var values = _held.Keys.Select(r => From(second, r)).Distinct().ToList();
        mixed = values.Count > 1;
        return values.Count == 1 ? values[0] : null;
    }

    /// <summary>The actions putting <paramref name="option"/> in place of each record's tag from the list.</summary>
    /// <param name="second">Whether the list is the second.</param>
    /// <param name="option">The tag picked; null to take the list's tag off.</param>
    public IReadOnlyList<ProjectAction> Pick(bool second, SlotOption? option) => Plan(record =>
    {
        var first = _held[record].First;
        if (From(second, record) == option)
        {
            return null;
        }
        // the other list keeps the first slot where it holds it; elsewhere the pick takes it
        var otherFirst = first is not null && Lists(!second).Contains(first);
        var other = From(!second, record);
        return option is not null
            ? otherFirst ? (first, option) : (option, other)
            : otherFirst ? (first, null) : (other, null);
    });

    /// <summary>The actions swapping each record's two tags; none unless <see cref="CanSwap"/>.</summary>
    public IReadOnlyList<ProjectAction> Swap() => CanSwap ? Plan(record => (_held[record].Second, _held[record].First)) : [];

    private List<ProjectAction> Plan(Func<FormKey, (SlotOption? First, SlotOption? Second)?> wanted)
    {
        var removes = new Dictionary<TraitState, List<FormKey>>();
        var applies = new Dictionary<TraitState, List<FormKey>>();
        static void Add(Dictionary<TraitState, List<FormKey>> into, TraitState trait, FormKey record) =>
            (into.TryGetValue(trait, out var records) ? records : into[trait] = []).Add(record);
        foreach (var record in _held.Keys)
        {
            if (wanted(record) is not var (first, second))
            {
                continue;
            }
            var (heldFirst, heldSecond) = _held[record];
            var firstChanged = first != heldFirst;
            if (firstChanged)
            {
                if ((first is not null ? _state(first.FirstSlot) : _fallback) is { } apply)
                {
                    Add(applies, apply, record);
                }
                else
                {
                    foreach (var applied in Applied(record, o => o.FirstSlot))
                    {
                        Add(removes, applied, record);
                    }
                }
            }
            if (second != heldSecond)
            {
                if (second is not null && _state(second.SecondSlot) is { } apply)
                {
                    Add(applies, apply, record);
                }
                else
                {
                    foreach (var applied in Applied(record, o => o.SecondSlot))
                    {
                        Add(removes, applied, record);
                    }
                }
            }
            // a second slot the plugin gave goes with an applied first, so it is kept by applying it
            else if (firstChanged && second is not null && _state(second.SecondSlot) is { } kept && !kept.AppliedOn.Contains(record))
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

    private IEnumerable<TraitState> Applied(FormKey record, Func<SlotOption, string> slot) =>
        First.Concat(Second).Select(o => _state(slot(o))).OfType<TraitState>().Where(s => s.AppliedOn.Contains(record));

    private SlotOption? From(bool second, FormKey record)
    {
        var (first, badge) = _held[record];
        var list = Lists(second);
        return first is not null && list.Contains(first) ? first : badge is not null && list.Contains(badge) ? badge : null;
    }

    private IReadOnlyList<SlotOption> Lists(bool second) => second ? Second : First;

    private bool Has(string trait, FormKey record) => _state(trait)?.PresentOn.Contains(record) ?? false;
}
