// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace PatchStudio.Views.Controls;

/// <summary>A drop-down whose list narrows to the items whose <see cref="TextSearch.TextBindingProperty"/> text or section holds what is typed.</summary>
[TemplatePart("PART_Search", typeof(TextBox))]
[TemplatePart("PART_List", typeof(ListBox))]
[PseudoClasses(":dropdownopen", ":pressed")]
internal sealed class SearchComboBox : TemplatedControl
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<SearchComboBox, IEnumerable?>(nameof(ItemsSource));

    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<SearchComboBox, object?>(nameof(SelectedItem), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<SearchComboBox, IDataTemplate?>(nameof(ItemTemplate));

    public static readonly StyledProperty<string?> PlaceholderTextProperty =
        AvaloniaProperty.Register<SearchComboBox, string?>(nameof(PlaceholderText));

    public static readonly StyledProperty<double> MaxDropDownHeightProperty =
        AvaloniaProperty.Register<SearchComboBox, double>(nameof(MaxDropDownHeight), 400);

    public static readonly StyledProperty<bool> IsDropDownOpenProperty =
        AvaloniaProperty.Register<SearchComboBox, bool>(nameof(IsDropDownOpen), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string> SearchProperty =
        AvaloniaProperty.Register<SearchComboBox, string>(nameof(Search), "", defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<BindingBase?> SectionBindingProperty =
        AvaloniaProperty.Register<SearchComboBox, BindingBase?>(nameof(SectionBinding));

    public static readonly DirectProperty<SearchComboBox, IReadOnlyList<object>> MatchesProperty =
        AvaloniaProperty.RegisterDirect<SearchComboBox, IReadOnlyList<object>>(nameof(Matches), c => c.Matches);

    private readonly ItemText _text = new();
    private readonly ItemText _section = new();
    private TextBox? _search;
    private ListBox? _list;

    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    public string? PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public double MaxDropDownHeight
    {
        get => GetValue(MaxDropDownHeightProperty);
        set => SetValue(MaxDropDownHeightProperty, value);
    }

    public bool IsDropDownOpen
    {
        get => GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>What is typed into the open drop-down.</summary>
    public string Search
    {
        get => GetValue(SearchProperty);
        set => SetValue(SearchProperty, value);
    }

    /// <summary>The section of an item, from the item; items of one follow each other under its name. Null for a list without sections.</summary>
    [AssignBinding]
    public BindingBase? SectionBinding
    {
        get => GetValue(SectionBindingProperty);
        set => SetValue(SectionBindingProperty, value);
    }

    /// <summary>The items the drop-down lists for <see cref="Search"/>, with a <see cref="SearchSection"/> before each section's first.</summary>
    public IReadOnlyList<object> Matches
    {
        get;
        private set => SetAndRaise(MatchesProperty, ref field, value);
    } = [];

    /// <summary>The text of the item picked; null when none is.</summary>
    public string? SelectedText => TextOf(SelectedItem);

    /// <returns>An item's text, as searched; null for no item.</returns>
    public string? TextOf(object? item) => item is null ? null : _text.Of(item);

    protected override AutomationPeer OnCreateAutomationPeer() => new SearchComboBoxAutomationPeer(this);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _search?.KeyDown -= SearchKeyDown;
        _list?.Tapped -= ListTapped;
        _list?.ContainerPrepared -= RowPrepared;
        _search = e.NameScope.Find<TextBox>("PART_Search");
        _list = e.NameScope.Find<ListBox>("PART_List");
        _search?.KeyDown += SearchKeyDown;
        _list?.Tapped += ListTapped;
        _list?.ContainerPrepared += RowPrepared;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemsSourceProperty || change.Property == SearchProperty)
        {
            Filter();
        }
        else if (change.Property == TextSearch.TextBindingProperty)
        {
            _text.Use(change.GetNewValue<BindingBase?>());
            Filter();
        }
        else if (change.Property == SectionBindingProperty)
        {
            _section.Use(change.GetNewValue<BindingBase?>());
            Filter();
        }
        else if (change.Property == IsDropDownOpenProperty)
        {
            var open = change.GetNewValue<bool>();
            PseudoClasses.Set(":dropdownopen", open);
            if (open)
            {
                Search = "";
                Filter();
                Highlight(SelectedItem ?? First());
                // the search box exists once the popup has opened
                Dispatcher.UIThread.Post(() => _search?.Focus(NavigationMethod.Tab));
            }
            else
            {
                Focus();
            }
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        // a press in the list bubbles here too
        if (!e.Handled && e.Source is Visual pressed && (pressed == this || this.IsVisualAncestorOf(pressed)) && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            PseudoClasses.Set(":pressed", true);
            IsDropDownOpen = !IsDropDownOpen;
            e.Handled = true;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        PseudoClasses.Set(":pressed", false);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && !IsDropDownOpen
            && (e.Key is Key.Enter or Key.Space or Key.F4 || (e.Key == Key.Down && e.KeyModifiers.HasFlag(KeyModifiers.Alt))))
        {
            IsDropDownOpen = true;
            e.Handled = true;
        }
    }

    // typing into the closed drop-down opens it with the typing as the search
    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (!e.Handled && !IsDropDownOpen && !string.IsNullOrWhiteSpace(e.Text))
        {
            IsDropDownOpen = true;
            Search = e.Text;
            Dispatcher.UIThread.Post(() => _search?.CaretIndex = Search.Length);
            e.Handled = true;
        }
    }

    private void SearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.Down or Key.Up && _list is not null && Matches.Count > 0)
        {
            var step = e.Key == Key.Down ? 1 : -1;
            var at = _list.SelectedIndex + step;
            while (at >= 0 && at < Matches.Count && Matches[at] is SearchSection)
            {
                at += step;
            }
            if (at >= 0 && at < Matches.Count)
            {
                Highlight(Matches[at]);
            }
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            Pick(_list?.SelectedItem);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            IsDropDownOpen = false;
            e.Handled = true;
        }
    }

    private void ListTapped(object? sender, TappedEventArgs e)
    {
        if ((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(true) is { IsEffectivelyEnabled: true })
        {
            Pick(_list?.SelectedItem);
        }
    }

    // rows are reused between headings and items
    private void RowPrepared(object? sender, ContainerPreparedEventArgs e)
    {
        var heading = Matches.ElementAtOrDefault(e.Index) as SearchSection;
        e.Container.IsEnabled = heading is null;
        AutomationProperties.SetHeadingLevel(e.Container, heading is null ? 0 : 1);
    }

    private void Pick(object? item)
    {
        if (item is not null)
        {
            SelectedItem = item;
        }
        IsDropDownOpen = false;
    }

    // keeps the highlighted item while it still matches, else the first match
    private void Filter()
    {
        var highlighted = _list?.SelectedItem;
        var search = Search.Trim();
        var matches = new List<object>();
        var under = "";
        foreach (var item in (ItemsSource ?? Array.Empty<object>()).Cast<object>())
        {
            var section = SectionBinding is null ? "" : _section.Of(item);
            if (search.Length > 0 && !Holds(_text.Of(item), search) && !Holds(section, search))
            {
                continue;
            }
            if (section != under && section.Length > 0)
            {
                matches.Add(new SearchSection(section));
            }
            under = section;
            matches.Add(item);
        }
        Matches = matches;
        Highlight(highlighted is not null && Matches.Contains(highlighted) ? highlighted : First());
    }

    private static bool Holds(string text, string search) => text.Contains(search, StringComparison.CurrentCultureIgnoreCase);

    private object? First() => Matches.FirstOrDefault(m => m is not SearchSection);

    private void Highlight(object? item)
    {
        if (_list is null)
        {
            return;
        }
        _list.SelectedItem = item;
        if (item is not null)
        {
            // the heading over a section's first item comes into view with it
            if (_list.SelectedIndex > 0 && Matches[_list.SelectedIndex - 1] is SearchSection heading)
            {
                _list.ScrollIntoView(heading);
            }
            _list.ScrollIntoView(item);
        }
    }

    // evaluates an item's text binding by binding to it as data context
    private sealed class ItemText : StyledElement
    {
        public static readonly StyledProperty<string?> TextProperty = AvaloniaProperty.Register<ItemText, string?>(nameof(Text));

        private BindingExpressionBase? _expression;

        public string? Text => GetValue(TextProperty);

        public void Use(BindingBase? binding)
        {
            _expression?.Dispose();
            _expression = binding is null ? null : Bind(TextProperty, binding);
        }

        public string Of(object item)
        {
            if (_expression is null)
            {
                return item.ToString() ?? "";
            }
            DataContext = item;
            return Text ?? "";
        }
    }
}
