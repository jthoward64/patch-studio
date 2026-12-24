// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using Avalonia;
using PatchStudio.Core.Inspection;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Inspection;

/// <summary>One row of the inspector: a field with its effective value and what set it, or one layer's value of a field opened up.</summary>
internal sealed class InspectorRowViewModel
{
    private const double IndentStep = 16;

    private InspectorRowViewModel(string name, int depth, string value, string? setBy, bool changed, bool isLayer, bool expandable, bool expanded, Action? toggle)
    {
        (Name, Indent, Value, SetBy, Changed, IsLayer, CanExpand, Expanded) = (name, new Thickness(depth * IndentStep, 0, 0, 0), value, setBy, changed, isLayer, expandable, expanded);
        Toggle = ReactiveCommand.Create(toggle ?? (() => { }));
    }

    /// <summary>The field's label, a list entry's position or value, or the layer.</summary>
    public string Name { get; }

    public Thickness Indent { get; }

    /// <summary>The effective value, or this layer's.</summary>
    public string Value { get; }

    /// <summary>The plugin, runtime framework or Edits that last changed the field; null on a layer's row.</summary>
    public string? SetBy { get; }

    /// <summary>Something after the record's own plugin changed the field, or this layer changed it from the one before.</summary>
    public bool Changed { get; }

    public bool IsLayer { get; }

    /// <summary>On a layer's row, a later layer changes the field again, so this layer's value does not count.</summary>
    public bool Overridden { get; private init; }

    public bool CanExpand { get; }

    public bool Expanded { get; }

    public string? ExpandTip { get; private init; }

    public ReactiveCommand<Unit, Unit> Toggle { get; }

    /// <param name="field">The field.</param>
    /// <param name="depth">How deep in the record it sits.</param>
    /// <param name="layers">The record's layers: each plugin in its chain, then each runtime framework and the Edits.</param>
    /// <param name="expanded">Whether its fields, or for a single value each layer's, are shown below it.</param>
    /// <param name="toggle">Shows or hides them.</param>
    public static InspectorRowViewModel Of(InspectedField field, int depth, IReadOnlyList<string> layers, bool expanded, Action toggle)
    {
        var expandable = field.Children.Count > 0 || layers.Count > 1;
        return new InspectorRowViewModel(
            Named(field), depth, Shown(FieldText.Effective(field)), layers[field.SetBy], field.Changed, isLayer: false, expandable, expanded, toggle)
        {
            ExpandTip = field.Children.Count > 0 ? Strings.InspectorToggleFields : expandable ? Strings.InspectorToggleLayers : null,
        };
    }

    /// <summary>The field's value in one layer.</summary>
    public static InspectorRowViewModel Layer(InspectedField field, int layer, int depth, IReadOnlyList<string> layers) =>
        new(layers[layer], depth, Shown(FieldText.At(field, layer)), null, FieldText.ChangedAt(field, layer), isLayer: true, expandable: false, expanded: false, null)
        {
            Overridden = FieldText.OverriddenAt(field, layer),
        };

    // a list entry named by its value has no label of its own
    private static string Named(InspectedField field) => FieldNames.Of(field.Name) is { Length: > 0 } name ? name : FieldText.LastHeld(field) ?? "";

    private static string Shown(string? value) => value ?? Strings.InspectorNotSet;
}
