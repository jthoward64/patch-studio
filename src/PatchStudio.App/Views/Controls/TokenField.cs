// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;

namespace PatchStudio.Views.Controls;

/// <summary>
/// Chips flowing in lines, then <see cref="Adder"/> taking the rest of the last line, or a line of its own once less than its
/// <see cref="Avalonia.Layout.Layoutable.MinWidth"/> is left; drawn in a <c>Border.tokens</c> it reads as one field.
/// </summary>
internal sealed class TokenField : Panel
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty = AvaloniaProperty.Register<TokenField, IEnumerable?>(nameof(ItemsSource));

    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty = AvaloniaProperty.Register<TokenField, IDataTemplate?>(nameof(ItemTemplate));

    public static readonly StyledProperty<Control?> AdderProperty = AvaloniaProperty.Register<TokenField, Control?>(nameof(Adder));

    private readonly List<Rect> _slots = [];
    private INotifyCollectionChanged? _watched;

    /// <summary>The chips' items.</summary>
    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    /// <summary>What adds a chip, kept after the chips; it keeps its focus while they change.</summary>
    public Control? Adder
    {
        get => GetValue(AdderProperty);
        set => SetValue(AdderProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == AdderProperty)
        {
            if (change.GetOldValue<Control?>() is { } old)
            {
                Children.Remove(old);
            }
            if (change.GetNewValue<Control?>() is { } adder)
            {
                Children.Add(adder);
            }
        }
        else if (change.Property == ItemsSourceProperty)
        {
            Watch(VisualRoot is not null);
            Chips();
        }
        else if (change.Property == ItemTemplateProperty)
        {
            Chips();
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Watch(true);
        Chips();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Watch(false);
    }

    private void Watch(bool attached)
    {
        _watched?.CollectionChanged -= Changed;
        _watched = attached ? ItemsSource as INotifyCollectionChanged : null;
        _watched?.CollectionChanged += Changed;
    }

    private void Changed(object? sender, NotifyCollectionChangedEventArgs e) => Chips();

    // a presenter per item, in order, before the adder
    private void Chips()
    {
        var items = ItemsSource?.Cast<object>().ToList() ?? [];
        var presenters = Children.OfType<ContentPresenter>().Where(p => p != Adder).ToList();
        for (var i = 0; i < Math.Max(items.Count, presenters.Count); i++)
        {
            if (i >= items.Count)
            {
                Children.Remove(presenters[i]);
            }
            else if (i < presenters.Count)
            {
                (presenters[i].Content, presenters[i].ContentTemplate) = (items[i], ItemTemplate);
            }
            else
            {
                Children.Insert(i, new ContentPresenter { Content = items[i], ContentTemplate = ItemTemplate });
            }
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        _slots.Clear();
        var (x, y, line, widest) = (0.0, 0.0, 0.0, 0.0);
        foreach (var child in Children)
        {
            var adder = child == Adder;
            child.Measure(adder ? new Size(double.PositiveInfinity, availableSize.Height) : Size.Infinity);
            var width = adder ? Math.Max(child.MinWidth, child.DesiredSize.Width) : child.DesiredSize.Width;
            if (x > 0 && x + width > availableSize.Width)
            {
                (x, y, line) = (0, y + line, 0);
            }
            if (adder && !double.IsInfinity(availableSize.Width))
            {
                width = availableSize.Width - x;
                child.Measure(new Size(width, availableSize.Height));
            }
            _slots.Add(new Rect(x, y, width, child.DesiredSize.Height));
            (x, line) = (x + width, Math.Max(line, child.DesiredSize.Height));
            widest = Math.Max(widest, x);
        }
        return new Size(widest, y + line);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var (child, slot) in Children.Zip(_slots))
        {
            child.Arrange(slot);
        }
        return finalSize;
    }
}
