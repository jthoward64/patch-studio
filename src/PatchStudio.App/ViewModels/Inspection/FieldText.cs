// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Inspection;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Inspection;

/// <summary>A field's value in one layer as the inspector shows it.</summary>
internal static class FieldText
{
    private const int Summarized = 3;

    /// <returns>A list's entry count and a sub-object's first few values; null where the layer does not set it.</returns>
    public static string? At(InspectedField field, int layer)
    {
        if (field.Errors[layer] is { } error)
        {
            return Formats.Format(Formats.FieldError, ProblemText.Of(error));
        }
        if (field.Values[layer] is not null || field.Children.Count == 0)
        {
            return field.Values[layer];
        }
        List<InspectedField> present = [.. field.Children.Where(c => Has(c, layer))];
        if (present.Count == 0)
        {
            return null;
        }
        if (present.All(c => c.Name is ['[', ..]))
        {
            return Formats.Format(Formats.InspectorEntries, present.Count);
        }
        List<string> values = [.. present.Select(c => At(c, layer)).OfType<string>().Where(t => t.Length > 0)];
        return string.Join("; ", values.Take(Summarized)) + (values.Count > Summarized ? "; …" : "");
    }

    /// <summary>The field's value once every layer applies; a list entry a later layer took out as the last value it had, marked so.</summary>
    public static string? Effective(InspectedField field)
    {
        var value = At(field, field.Values.Count - 1);
        if (value is not null || field.Name is not ['[', ..])
        {
            return value;
        }
        return LastHeld(field) is { } had ? Formats.Format(Formats.InspectorRemoved, had) : null;
    }

    /// <summary>The value in the last layer that has one.</summary>
    public static string? LastHeld(InspectedField field) =>
        Enumerable.Range(0, field.Values.Count).Reverse().Select(i => At(field, i)).OfType<string>().FirstOrDefault();

    /// <summary>Whether the layer differs from the one before it.</summary>
    public static bool ChangedAt(InspectedField field, int layer) => layer > 0 && At(field, layer) != At(field, layer - 1);

    /// <summary>Whether the layer sets the field and a later layer decides it again rather than building on it, so the layer's value does not count.</summary>
    public static bool OverriddenAt(InspectedField field, int layer) =>
        (layer == 0 ? At(field, 0) is not null : ChangedAt(field, layer)) && Enumerable.Range(layer + 1, field.Values.Count - layer - 1).Any(l => DecidesAt(field, l));

    // a change building on the value before, such as adding to a number, leaves it counting
    private static bool DecidesAt(InspectedField field, int layer) =>
        ChangedAt(field, layer) && (field.Children.Count > 0 ? field.Children.Any(c => DecidesAt(c, layer)) : (field.Decided ?? field.Values)[layer] != field.Values[layer - 1]);

    private static bool Has(InspectedField field, int layer) =>
        field.Values[layer] is not null || field.Errors[layer] is not null || field.Children.Any(c => Has(c, layer));
}
