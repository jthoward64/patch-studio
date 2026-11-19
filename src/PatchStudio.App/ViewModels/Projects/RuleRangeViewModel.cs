// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The bounds a rule being written puts on one number field; both empty for none.</summary>
internal sealed class RuleRangeViewModel : ReactiveObject
{
    /// <param name="field">The field.</param>
    /// <param name="range">The bounds the rule holds already, if any.</param>
    public RuleRangeViewModel(RecordField field, InRange? range)
    {
        Field = field;
        Label = RecordLabels.Field(field);
        (Min, Max) = (Text(range?.Min), Text(range?.Max));
    }

    public RecordField Field { get; }

    public string Label { get; }

    public string Min
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string Max
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The test; null for none; or why the bounds are not numbers.</summary>
    public (InRange? Range, string? Problem) Read()
    {
        var (min, max) = (Number(Min), Number(Max));
        if (min is { Ok: false } || max is { Ok: false })
        {
            return (null, Formats.Format(Formats.EditInvalidNumber, Label));
        }
        return min?.Value is null && max?.Value is null ? (null, null) : (new InRange(Field, min?.Value, max?.Value), null);
    }

    private static (bool Ok, double? Value)? Number(string text) =>
        text.Trim() is { Length: > 0 } trimmed
            ? double.TryParse(trimmed, NumberStyles.Float, CultureInfo.CurrentCulture, out var value) ? (true, value) : (false, null)
            : null;

    private static string Text(double? value) => value?.ToString(CultureInfo.CurrentCulture) ?? "";
}
