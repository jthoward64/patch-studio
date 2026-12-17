// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Traits;
using PatchStudio.ViewModels.Traits.Layout;

namespace PatchStudio.Tests.Traits;

/// <summary>The Traits panel's layouts, walked as a user reads them.</summary>
internal static class TraitTree
{
    /// <returns>The row with that label in a group of checkboxes or radios or among a select's toggles, anywhere in the panel's layouts.</returns>
    public static TraitRowViewModel? Row(TraitsViewModel traits, string label) =>
        traits.Layouts.SelectMany(l => Nodes(l.Root)).SelectMany(n => n switch
        {
            TraitChecksViewModel checks => checks.Rows,
            TraitSelectViewModel select => select.Toggles,
            _ => [],
        }).FirstOrDefault(r => r.DisplayName == label);

    /// <returns>The tooltips of the Trait with that qualified name as a row, chip or entry, anywhere in the panel's layouts.</returns>
    public static IEnumerable<string?> Tips(TraitsViewModel traits, string qualified) =>
        traits.Layouts.SelectMany(l => Nodes(l.Root)).SelectMany(n => n switch
        {
            TraitChecksViewModel checks => checks.Rows.Where(r => r.State.Trait.QualifiedName == qualified).Select(r => r.Tip),
            TraitSelectViewModel select => [
                .. select.Toggles.Where(r => r.State.Trait.QualifiedName == qualified).Select(r => r.Tip),
                .. select.Dropdown.Options.Where(o => o.Key == qualified).Select(o => o.Tip),
            ],
            TraitListViewModel list => [
                .. list.Chips.Where(r => r.State.Trait.QualifiedName == qualified).Select(r => r.Tip),
                .. list.Choices.Where(o => o.Key == qualified).Select(o => o.Tip),
            ],
            _ => [],
        });

    /// <returns>The group of checkboxes or radios holding the Trait with that name, anywhere in the panel's layouts.</returns>
    public static TraitChecksViewModel? Checks(TraitsViewModel traits, string trait) =>
        traits.Layouts.SelectMany(l => Nodes(l.Root)).OfType<TraitChecksViewModel>().FirstOrDefault(c => c.Rows.Any(r => r.State.Trait.Trait.Info.Name == trait));

    /// <returns>The box typing the value of the Trait with that name, anywhere in the panel's layouts.</returns>
    public static TraitFieldViewModel? Field(TraitsViewModel traits, string trait) =>
        traits.Layouts.SelectMany(l => Nodes(l.Root)).OfType<TraitFieldViewModel>().FirstOrDefault(f => f.Row.State.Trait.Trait.Info.Name == trait);

    /// <returns>The dropdown offering an entry with that label, anywhere in the panel's layouts.</returns>
    public static TraitDropdownViewModel? Select(TraitsViewModel traits, string label) =>
        traits.Layouts.SelectMany(l => Nodes(l.Root)).OfType<TraitSelectViewModel>().Select(s => s.Dropdown).FirstOrDefault(d => d.Options.Any(o => o.Label == label));

    /// <returns>The branch choice with that name, anywhere in the panel's layouts.</returns>
    public static TraitChoiceViewModel? Choice(TraitsViewModel traits, string name) =>
        traits.Layouts.SelectMany(l => Nodes(l.Root)).OfType<TraitChoiceViewModel>().FirstOrDefault(c => c.Name == name);

    /// <returns>The select with that name, or alone under a card with it, anywhere in the panel's layouts.</returns>
    public static TraitSelectViewModel? SelectNamed(TraitsViewModel traits, string name) => Named<TraitSelectViewModel>(traits, name);

    /// <returns>The chip list with that name, or alone under a card with it, anywhere in the panel's layouts.</returns>
    public static TraitListViewModel? ListNamed(TraitsViewModel traits, string name) => Named<TraitListViewModel>(traits, name);

    private static T? Named<T>(TraitsViewModel traits, string name)
        where T : TraitNodeViewModel =>
        traits.Layouts.SelectMany(l => Nodes(l.Root)).Select(n => n switch
        {
            T named when named.Name == name => named,
            TraitSectionViewModel { Children: [T alone] } section when section.Name == name => alone,
            _ => null,
        }).FirstOrDefault(n => n is not null);

    /// <returns>The card or band with that title, anywhere in the panel's layouts.</returns>
    public static TraitSectionViewModel? Titled(TraitsViewModel traits, string name) =>
        traits.Layouts.SelectMany(l => Nodes(l.Root)).OfType<TraitSectionViewModel>().FirstOrDefault(s => s is TraitCardViewModel or TraitBandViewModel && s.Name == name);

    /// <returns>The nodes whose name contains that text, anywhere in the panel's layouts.</returns>
    public static IEnumerable<TraitNodeViewModel> Named(TraitsViewModel traits, string text) =>
        traits.Layouts.SelectMany(l => Nodes(l.Root)).Where(n => n.Name?.Contains(text, StringComparison.Ordinal) == true);

    private static IEnumerable<TraitNodeViewModel> Nodes(TraitNodeViewModel? node) => node switch
    {
        null => [],
        TraitSectionViewModel section => [section, .. section.Children.SelectMany(Nodes)],
        TraitSelectViewModel select => [select, .. Nodes(select.Refinement)],
        TraitChoiceViewModel choice => [choice, .. Nodes(choice.Content)],
        _ => [node],
    };
}
