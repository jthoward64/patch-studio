// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Layout;

/// <summary>Layouts derived from Traits alone.</summary>
public static class TraitLayouts
{
    /// <summary>A checkbox group per <see cref="TraitInfo.Category"/>, in the order the categories first appear, then a box per <see cref="IValueTrait"/>.</summary>
    public static TraitNode ByCategory(IEnumerable<ITrait> traits)
    {
        List<ITrait> all = [.. traits];
        return new TraitSection(null,
        [
            .. all.Where(t => t is not IValueTrait).GroupBy(t => t.Info.Category).Select(g => new TraitCheckboxes(g.Key, [.. g.Select(t => t.Info.Name)])),
            .. Fields(all),
        ]);
    }

    /// <summary>A box per <see cref="IValueTrait"/> among the Traits, labelled with its name.</summary>
    /// <param name="traits">The Traits.</param>
    public static IEnumerable<TraitField> Fields(IEnumerable<ITrait> traits) =>
        traits.OfType<IValueTrait>().Select(t => new TraitField(t.Info.DisplayName, t.Info.Name));

    /// <summary>Every Trait a node and the nodes under it name, both slots of a pair included.</summary>
    public static IEnumerable<string> Traits(TraitNode node) => node switch
    {
        TraitSection section => section.Children.SelectMany(Traits),
        TraitCheckboxes checkboxes => checkboxes.Traits,
        TraitRadios radios => radios.Traits,
        TraitList list => list.Traits,
        TraitField field => [field.Trait],
        TraitSelect select => select.Traits.Concat(select.Toggles ?? []).Concat(select.Refinement is { } refinement ? Traits(refinement) : []),
        TraitPair pair => Traits(pair.First).Concat(Traits(pair.Second)),
        TraitChoice choice => choice.Branches.SelectMany(b => Traits(b.Content)),
    };
}
