// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Dock.Model.Controls;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

[SuppressMessage("Performance", "CA1812", Justification = "Created by the data template in MainWindow.axaml")]
internal sealed partial class ProjectView : UserControl
{
    private IDisposable? _reset;
    private Window? _window;

    public ProjectView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            Save();
            Lay(DataContext as ProjectViewModel, saved: true);
        };
        // before the window tears its controls down, which empties the layout
        AttachedToVisualTree += (_, _) =>
        {
            _window = TopLevel.GetTopLevel(this) as Window;
            _window?.Closing += SaveOnClosing;
        };
        DetachedFromVisualTree += (_, _) =>
        {
            _window?.Closing -= SaveOnClosing;
            _window = null;
        };
    }

    private void SaveOnClosing(object? sender, WindowClosingEventArgs e) => Save();

    private void Lay(ProjectViewModel? project, bool saved)
    {
        _reset?.Dispose();
        if (project is null)
        {
            return;
        }
        var factory = new ProjectDockFactory(project);
        var layout = (saved ? LayoutStore.Load(factory) : null) ?? factory.CreateLayout();
        factory.InitLayout(layout);
        Panels.Factory = factory;
        Panels.Layout = layout;
        _reset = project.ResetLayout.Subscribe(_ =>
        {
            LayoutStore.Forget();
            Lay(project, saved: false);
        });
    }

    private void Save()
    {
        if (Panels.Layout is IRootDock layout)
        {
            LayoutStore.Save(layout);
        }
    }
}
