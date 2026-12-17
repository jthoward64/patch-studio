// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace PatchStudio.Views.Controls;

/// <summary>A list whose rows hold fields, selecting the row whose field has the focus.</summary>
internal sealed class FieldList : ListBox
{
    protected override Type StyleKeyOverride => typeof(ListBox);

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        // a list within a row has rows of its own
        if ((e.Source as Control)?.GetSelfAndVisualAncestors().OfType<ListBoxItem>().FirstOrDefault(i => ItemsControlFromItemContainer(i) == this) is { } row)
        {
            SelectedItem = ItemFromContainer(row);
        }
    }
}
