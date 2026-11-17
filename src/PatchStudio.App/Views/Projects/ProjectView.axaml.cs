// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Reactive;
using System.Reactive.Disposables;
using Avalonia.Controls;
using Dock.Model.Controls;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

[SuppressMessage("Performance", "CA1812", Justification = "Created by the data template in MainWindow.axaml")]
internal sealed partial class ProjectView : UserControl
{
    private IDisposable? _requests;
    private Window? _window;

    public ProjectView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            Save();
            Lay(DataContext as ProjectViewModel, null);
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

    // the layout in use, or with a choice, that layout
    private void Lay(ProjectViewModel? project, LayoutChoice? choice)
    {
        _requests?.Dispose();
        if (project is null)
        {
            return;
        }
        var factory = new ProjectDockFactory(project);
        var layout = (choice is null ? LayoutStore.Load(factory, LayoutLibrary.Current) : null) ?? Build(factory, choice ?? LayoutLibrary.Default);
        factory.InitLayout(layout);
        Panels.Factory = factory;
        Panels.Layout = layout;
        factory.Shown(layout);
        _requests = StableCompositeDisposable.Create(
            project.ResetLayout.Subscribe(_ => Lay(project, LayoutLibrary.Default)),
            project.ApplyLayout.Subscribe(c => Lay(project, c)),
            project.SaveLayout.RegisterHandler(context =>
            {
                if (LayoutLibrary.PathOf(context.Input) is { } path && Panels.Layout is IRootDock current)
                {
                    LayoutStore.Save(current, path);
                }
                context.SetOutput(Unit.Default);
            }));
    }

    // a saved layout that is gone or unreadable falls back to the standard one
    private static IRootDock Build(ProjectDockFactory factory, LayoutChoice choice) =>
        (!choice.Preset && LayoutLibrary.PathOf(choice.Name) is { } path ? LayoutStore.Load(factory, path) : null)
        ?? factory.Preset(choice.Preset ? choice.Name : LayoutLibrary.StandardPreset);

    private void Save()
    {
        if (Panels.Layout is IRootDock layout)
        {
            LayoutStore.Save(layout, LayoutLibrary.Current);
        }
    }
}
