// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.Views.Projects;

/// <summary>What a list is filtered by, a chip each on one line, and a button that shows those that do not fit.</summary>
internal sealed partial class FilterChipsView : UserControl
{
    public static readonly StyledProperty<IReadOnlyList<object?>> HiddenProperty = AvaloniaProperty.Register<FilterChipsView, IReadOnlyList<object?>>(nameof(Hidden), []);

    public FilterChipsView() => InitializeComponent();

    /// <summary>The chips that do not fit on the line.</summary>
    public IReadOnlyList<object?> Hidden
    {
        get => GetValue(HiddenProperty);
        set => SetValue(HiddenProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != HiddenProperty)
        {
            return;
        }
        var text = Formats.Format(Formats.ChipsMore, Hidden.Count);
        (More.Content, More.IsVisible, HiddenChips.ItemsSource) = (text, Hidden.Count > 0, Hidden);
        AutomationProperties.SetName(More, text);
        ToolTip.SetTip(More, string.Join('\n', Hidden.OfType<FilterChip>().Select(c => c.Text)));
        if (Hidden.Count == 0)
        {
            More.Flyout?.Hide();
        }
    }
}
