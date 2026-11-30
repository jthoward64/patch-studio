// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Layout;

namespace PatchStudio.Patchers.Tests;

/// <summary>A layout as one line of text, each node its kind, name and Traits, for comparing whole trees.</summary>
internal static class LayoutText
{
    public static string Of(TraitNode node) => node switch
    {
        TraitSection section => $"{(section.Collapsed ? "Fold" : section.Card ? "Card" : "Section")}({section.Name})[{Children(section)}]",
        TraitSelect select => $"Select({select.Name}:{string.Join(",", select.Traits)}{(select.Toggles is { } toggles ? "+" + string.Join(",", toggles) : "")})",
        TraitList list => $"List({list.Name}:{string.Join(",", list.Traits)})",
        TraitCheckboxes checks => $"Checks({checks.Name}:{string.Join(",", checks.Traits)})",
        TraitRadios radios => $"Radios({radios.Name}:{string.Join(",", radios.Traits)})",
        _ => $"{node.GetType().Name}({node.Name})",
    };

    // a card beside the next joined to it by an ampersand
    private static string Children(TraitSection section) =>
        string.Concat(section.Children.Select((c, i) => Of(c) + (i == section.Children.Count - 1 ? "" : c is TraitSection { SharesRowWithNext: true } ? " & " : " ")));
}
