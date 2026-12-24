// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Layout;
using Dock.Avalonia.Controls;

namespace PatchStudio.Views.Projects;

/// <summary>Holds the title in a tool panel's tab to the tab's width, so that it can be cut.</summary>
internal static class TabTitles
{
    /// <summary>Changes every tool tab as its template is applied.</summary>
    public static void Install() => ToolTabStripItem.TemplateAppliedEvent.AddClassHandler<ToolTabStripItem>((_, e) => Hold(e.NameScope));

    // a stack measures its children without a limit along its own direction; a style cannot turn these, as the template sets them
    private static void Hold(INameScope scope)
    {
        if (scope.Find<StackPanel>("DragTool") is not { } outer)
        {
            return;
        }
        outer.Orientation = Orientation.Vertical;
        foreach (var inner in outer.Children.OfType<StackPanel>())
        {
            inner.Orientation = Orientation.Vertical;
        }
    }
}
