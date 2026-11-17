// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Traits;
using PatchStudio.ViewModels.Traits.Layout;

namespace PatchStudio.Tests.Traits;

/// <summary>The Traits panel's layouts, walked as a user reads them.</summary>
internal static class TraitTree
{
    /// <returns>The row with that label in a group of checkboxes or radios, anywhere in the panel's layouts.</returns>
    public static TraitRowViewModel? Row(TraitsViewModel traits, string label) =>
        traits.Layouts.SelectMany(l => Nodes(l.Root)).OfType<TraitChecksViewModel>().SelectMany(c => c.Rows).FirstOrDefault(r => r.DisplayName == label);

    private static IEnumerable<TraitNodeViewModel> Nodes(TraitNodeViewModel? node) => node switch
    {
        null => [],
        TraitSectionViewModel section => [section, .. section.Children.SelectMany(Nodes)],
        TraitSelectViewModel select => [select, .. Nodes(select.Refinement)],
        TraitChoiceViewModel choice => [choice, .. Nodes(choice.Content)],
        _ => [node],
    };
}
