// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Layout;

/// <summary>Layouts derived from Traits alone.</summary>
public static class TraitLayouts
{
    /// <summary>A checkbox group per <see cref="TraitInfo.Category"/>, in the order the categories first appear.</summary>
    public static TraitNode ByCategory(IEnumerable<ITrait> traits) =>
        new TraitSection(null, [.. traits.GroupBy(t => t.Info.Category).Select(g => new TraitCheckboxes(g.Key, [.. g.Select(t => t.Info.Name)]))]);

    /// <summary>Every Trait a node and the nodes under it name, both slots of a pair's options and branch defaults included.</summary>
    public static IEnumerable<string> Traits(TraitNode node) => node switch
    {
        TraitSection section => section.Children.SelectMany(Traits),
        TraitCheckboxes checkboxes => checkboxes.Traits,
        TraitRadios radios => radios.Traits,
        TraitList list => list.Traits,
        TraitSelect select => select.Traits.Concat(select.Toggles ?? []).Concat(select.Refinement is { } refinement ? Traits(refinement) : []),
        TraitPair pair => pair.First.Concat(pair.Second).SelectMany(o => new[] { o.FirstSlot, o.SecondSlot }),
        TraitChoice choice => choice.Branches.SelectMany(b => b.Default is { } d ? Traits(b.Content).Prepend(d) : Traits(b.Content)),
    };
}
