// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using PatchStudio.Resources;

namespace PatchStudio.Views.Projects.Panels;

/// <summary>A document tab's icon: a pin on a kept Traits tab, nothing on the others.</summary>
internal sealed class TabIcons : IDataTemplate
{
    public bool Match(object? data) => true;

    public Control? Build(object? param)
    {
        if (param is not KeptTraitsPanel)
        {
            return new Panel();
        }
        var pin = new Avalonia.Controls.Shapes.Path { Classes = { "glyph" } };
        pin.Bind(Avalonia.Controls.Shapes.Path.DataProperty, pin.GetResourceObservable("PinIcon", v => v as Geometry));
        var icon = new Viewbox { Width = 12, Height = 12, VerticalAlignment = VerticalAlignment.Center, Child = pin };
        ToolTip.SetTip(icon, Strings.KeptTabTip);
        Avalonia.Automation.AutomationProperties.SetName(icon, Strings.KeptTabTip);
        return icon;
    }
}
