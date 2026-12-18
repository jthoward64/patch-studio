// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace PatchStudio.Views.Controls;

/// <summary>One choice of a few as a strip of joined <see cref="Segment"/>s, as wide as each other, the one whose value is chosen pressed.</summary>
internal sealed class SegmentedSwitch : ItemsControl
{
    public static readonly StyledProperty<object?> SelectedValueProperty =
        AvaloniaProperty.Register<SegmentedSwitch, object?>(nameof(SelectedValue), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Raised after a segment is clicked and <see cref="SelectedValue"/> took its value.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> ChosenEvent = RoutedEvent.Register<SegmentedSwitch, RoutedEventArgs>(nameof(Chosen), RoutingStrategies.Bubble);

    private static readonly FuncTemplate<Panel?> Row = new(() => new UniformGrid { Rows = 1 });

    public SegmentedSwitch()
    {
        Classes.Add("segments");
        ItemsPanel = Row;
        HorizontalAlignment = HorizontalAlignment.Left;
        AddHandler(Button.ClickEvent, Clicked);
    }

    /// <summary>The chosen segment's <see cref="Segment.Value"/>.</summary>
    public object? SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? Chosen
    {
        add => AddHandler(ChosenEvent, value);
        remove => RemoveHandler(ChosenEvent, value);
    }

    protected override Type StyleKeyOverride => typeof(ItemsControl);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedValueProperty)
        {
            Press();
        }
    }

    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        Press();
    }

    private void Clicked(object? sender, RoutedEventArgs e)
    {
        if (e.Source is Segment segment && Items.Contains(segment))
        {
            SetCurrentValue(SelectedValueProperty, segment.Value);
            Press();
            RaiseEvent(new RoutedEventArgs(ChosenEvent, this));
        }
    }

    private void Press()
    {
        foreach (var segment in Items.OfType<Segment>())
        {
            segment.IsChecked = Equals(segment.Value, SelectedValue);
        }
    }
}
