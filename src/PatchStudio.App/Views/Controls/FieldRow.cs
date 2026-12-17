// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;

namespace PatchStudio.Views.Controls;

/// <summary>
/// A form field beside its label, the label in a column every field row under the same <see cref="Grid.IsSharedSizeScopeProperty"/> shares,
/// and an optional note under the field.
/// </summary>
[PseudoClasses(":labelled")]
internal sealed class FieldRow : ContentControl
{
    public static readonly StyledProperty<string?> LabelProperty = AvaloniaProperty.Register<FieldRow, string?>(nameof(Label));

    public static readonly StyledProperty<object?> LabelTipProperty = AvaloniaProperty.Register<FieldRow, object?>(nameof(LabelTip));

    public static readonly StyledProperty<object?> NoteProperty = AvaloniaProperty.Register<FieldRow, object?>(nameof(Note));

    /// <summary>Its label; none leaves the label column empty, so the field still lines up.</summary>
    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public object? LabelTip
    {
        get => GetValue(LabelTipProperty);
        set => SetValue(LabelTipProperty, value);
    }

    /// <summary>Shown under the field, in line with it.</summary>
    public object? Note
    {
        get => GetValue(NoteProperty);
        set => SetValue(NoteProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == LabelProperty)
        {
            PseudoClasses.Set(":labelled", !string.IsNullOrEmpty(change.GetNewValue<string?>()));
        }
    }
}
