// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using Avalonia.Controls;
using Dock.Model.Controls;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

[SuppressMessage("Performance", "CA1812", Justification = "Created by the data template in MainWindow.axaml")]
internal sealed partial class ProjectView : UserControl
{
    private IDisposable? _requests;

    // the layouts of the project last laid out, which its layout is saved to
    private LayoutLibrary? _layouts;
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
        _layouts = project.Layouts;
        var factory = new ProjectDockFactory(project);
        var layout = (choice is null ? LayoutStore.Load(factory, _layouts.Current) : null) ?? Build(factory, _layouts, choice ?? _layouts.Default);
        factory.InitLayout(layout);
        Panels.Factory = factory;
        Panels.Layout = layout;
        foreach (var tab in project.Kept)
        {
            factory.Keep(layout, tab);
        }
        factory.Shown(layout);
        var kept = Observable.FromEventPattern<NotifyCollectionChangedEventHandler, NotifyCollectionChangedEventArgs>(
                h => ((INotifyCollectionChanged)project.Kept).CollectionChanged += h, h => ((INotifyCollectionChanged)project.Kept).CollectionChanged -= h)
            .SelectMany(e => e.EventArgs.NewItems?.OfType<TraitsTab>() ?? []);
        _requests = StableCompositeDisposable.Create(
            kept.Subscribe(tab => factory.SetActiveDockable(factory.Keep(layout, tab))),
            project.ResetLayout.Subscribe(_ => Lay(project, project.Layouts.Default)),
            project.ApplyLayout.Subscribe(c => Lay(project, c)),
            project.ShowPanel.Subscribe(id => factory.Show(layout, id)),
            project.References?.AskBase.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new PickRecordWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))) ?? Disposable.Empty,
            project.AskNewLocation.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new NewLocationWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.SaveLayout.RegisterHandler(context =>
            {
                if (project.Layouts.PathOf(context.Input) is { } path && Panels.Layout is IRootDock current)
                {
                    LayoutStore.Save(current, path);
                }
                context.SetOutput(Unit.Default);
            }));
    }

    // a saved layout that is gone or unreadable falls back to the standard one
    private static IRootDock Build(ProjectDockFactory factory, LayoutLibrary layouts, LayoutChoice choice) =>
        (!choice.Preset && layouts.PathOf(choice.Name) is { } path ? LayoutStore.Load(factory, path) : null)
        ?? factory.Preset(choice.Preset ? choice.Name : LayoutLibrary.StandardPreset);

    private void Save()
    {
        if (Panels.Layout is IRootDock layout && _layouts is not null)
        {
            LayoutStore.Save(layout, _layouts.Current);
        }
    }
}
