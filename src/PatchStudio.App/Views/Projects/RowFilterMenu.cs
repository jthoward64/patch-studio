// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using Avalonia.Automation;
using Avalonia.Collections;
using Avalonia.Controls;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.Views.Projects;

/// <summary>The Filter By menu of a record: what it has of each kind of filter, to show the records with it or hide them.</summary>
internal sealed class RowFilterMenu
{
    private readonly MenuItem _menu;
    private readonly AvaloniaList<Control> _items = [];
    // the record last asked about, so values read late for another are dropped
    private object? _asked;

    public RowFilterMenu(MenuItem menu)
    {
        _menu = menu;
        menu.ItemsSource = _items;
    }

    /// <summary>Fills the menu for the record: the quick kinds first, those read slower under them once read.</summary>
    [SuppressMessage("Design", "CA1031", Justification = "A lookup can fail in any way; the menu says why")]
    public async Task Fill(RecordFilters filters, RecordRowViewModel? row)
    {
        var asked = _asked = new object();
        _items.Clear();
        _menu.IsEnabled = row is not null;
        if (row is null)
        {
            return;
        }
        var costly = filters.KindsOf(row, costly: true);
        var note = Note(Formats.Format(Formats.Reading, Punctuation.List([.. costly.Where(k => !k.InSections).Select(k => k.TitleOf(null))])));
        _items.Add(note);
        try
        {
            var slow = filters.ValuesOf(row, costly);
            var quick = await filters.ValuesOf(row, filters.KindsOf(row, costly: false)).ConfigureAwait(true);
            if (asked != _asked)
            {
                return;
            }
            _items.InsertRange(0, quick.Select(g => GroupItem(filters, g)));
            var read = await slow.ConfigureAwait(true);
            if (asked != _asked)
            {
                return;
            }
            _items.AddRange(read.Select(g => GroupItem(filters, g)));
            if (_items.Count > 1)
            {
                _ = _items.Remove(note);
            }
            else
            {
                note.Header = Strings.FacetNone;
            }
        }
        catch (Exception e)
        {
            if (asked == _asked)
            {
                note.Header = ProblemText.Of(e);
            }
        }
    }

    private static MenuItem GroupItem(RecordFilters filters, RowFilterGroup group)
    {
        var item = new MenuItem { Header = Text(group.Title) };
        AutomationProperties.SetName(item, group.Title);
        foreach (var value in group.Values)
        {
            item.Items.Add(ValueItem(filters, value, FacetState.Include));
        }
        if (group.CanExclude)
        {
            var exclude = new MenuItem { Header = Strings.RowFilterExclude };
            foreach (var value in group.Values)
            {
                exclude.Items.Add(ValueItem(filters, value, FacetState.Exclude));
            }
            item.Items.Add(new Separator());
            item.Items.Add(exclude);
        }
        return item;
    }

    // ticked while it filters so, and then takes the filter off
    private static MenuItem ValueItem(RecordFilters filters, FilterOffer value, FacetState state)
    {
        var item = new MenuItem { Header = Text(value.Label), ToggleType = MenuItemToggleType.CheckBox, IsChecked = filters.StateOf(value) == state };
        AutomationProperties.SetName(item, value.Label);
        item.Click += (_, _) => filters.Set(value, filters.StateOf(value) == state ? FacetState.Off : state);
        return item;
    }

    private static MenuItem Note(string text) => new() { Header = text, IsEnabled = false };

    // an underscore in a plain header would mark an access key
    private static TextBlock Text(string text) => new() { Text = text };
}
