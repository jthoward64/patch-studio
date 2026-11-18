// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.VisualTree;
using Dock.Avalonia.Controls;
using Dock.Model.Core;
using PatchStudio.Resources;
using Path = Avalonia.Controls.Shapes.Path;

namespace PatchStudio.Views.Projects;

/// <summary>A button in each docked panel's header showing the panel over the whole layout.</summary>
internal static class PanelExpand
{
    public const string ButtonName = "PanelExpandButton";

    /// <summary>Adds the button to every tool header as its template is applied.</summary>
    public static void Install() =>
        ToolChromeControl.TemplateAppliedEvent.AddClassHandler<ToolChromeControl>((chrome, e) => Add(chrome, e.NameScope));

    // beside the header's own buttons, looking as they do; Dock's template has no place for another
    private static void Add(ToolChromeControl chrome, INameScope scope)
    {
        if (scope.Find<Button>("PART_MenuButton") is not { } menu || menu.GetVisualParent() is not Panel buttons || buttons.Children.Any(c => c.Name == ButtonName))
        {
            return;
        }
        var glyph = new Path { Data = (Geometry?)chrome.FindResource("PanelExpandIcon") };
        if (scope.Find<Path>("PART_MenuPath") is { } menuPath)
        {
            glyph[!Shape.FillProperty] = menuPath[!Shape.FillProperty];
        }
        var expand = new Button { Name = ButtonName, Theme = menu.Theme, Content = new Viewbox { Child = glyph } };
        ToolTip.SetTip(expand, Strings.PanelExpand);
        AutomationProperties.SetName(expand, Strings.PanelExpand);
        expand.Bind(Visual.IsVisibleProperty, chrome.GetObservable(ToolChromeControl.IsFloatingProperty).Select(floating => !floating));
        expand.Click += (_, _) =>
        {
            if (chrome.DataContext is IDock { ActiveDockable: { } panel } && chrome.FindAncestorOfType<ProjectView>() is { } view)
            {
                view.Expand(panel);
            }
        };
        buttons.Children.Insert(buttons.Children.IndexOf(menu), expand);
    }
}
