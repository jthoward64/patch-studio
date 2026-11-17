// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

[SuppressMessage("Performance", "CA1812", Justification = "Created by the data template in MainWindow.axaml")]
internal sealed partial class ProjectView : UserControl
{
    public ProjectView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Lay(DataContext as ProjectViewModel);
    }

    private void Lay(ProjectViewModel? project)
    {
        if (project is null)
        {
            return;
        }
        var factory = new ProjectDockFactory(project);
        Panels.Factory = factory;
        Panels.Layout = factory.CreateLayout();
    }
}
