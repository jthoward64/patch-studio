// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Specialized;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using Dock.Model.Controls;
using Dock.Model.Core;
using PatchStudio.Resources;
using PatchStudio.Views.Health;
using PatchStudio.Views.Inspection;
using PatchStudio.Views.Projects.Panels;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

internal sealed partial class ProjectView : UserControl
{
    private IDisposable? _requests;

    // the layouts of the project last laid out, which its layout is saved to
    private LayoutLibrary? _layouts;
    private Window? _window;
    private readonly SideWindowHost[] _windows;

    static ProjectView()
    {
        PanelExpand.Install();
        TabTitles.Install();
    }

    public ProjectView()
    {
        InitializeComponent();
        _windows =
        [
            new(() => _window, (p, show) => p.Health.Open.Subscribe(_ => show()), p => new HealthWindow(p.Health), p => p.Health.List.Close()),
            new(() => _window, (p, show) => p.Compare?.Open.Subscribe(_ => show()) ?? Disposable.Empty, p => new CompareWindow(p.Compare!), p => p.Compare!.Close()),
        ];
        // the hold takes keys too, before any panel sees them
        AddHandler(KeyDownEvent, HeldKey, RoutingStrategies.Tunnel);
        AddHandler(TextInputEvent, Held, RoutingStrategies.Tunnel);
        DataContextChanged += (_, _) =>
        {
            Save();
            Lay(DataContext as ProjectViewModel, null);
            FollowWindows(DataContext as ProjectViewModel);
        };
        // before the window tears its controls down, which empties the layout
        AttachedToVisualTree += (_, _) =>
        {
            _window = TopLevel.GetTopLevel(this) as Window;
            _window?.Closing += SaveOnClosing;
            FollowWindows(DataContext as ProjectViewModel);
        };
        DetachedFromVisualTree += (_, _) =>
        {
            FollowWindows(null);
            _window?.Closing -= SaveOnClosing;
            _window = null;
        };
    }

    private void FollowWindows(ProjectViewModel? project)
    {
        foreach (var window in _windows)
        {
            window.Follow(project);
        }
    }

    private void SaveOnClosing(object? sender, WindowClosingEventArgs e) => Save();

    /// <summary>Shows a panel over the whole layout, leaving the layout as it is.</summary>
    public void Expand(IDockable panel)
    {
        ExpandedTitle.Text = panel.Title;
        ExpandedPanel.Content = new PanelViews().Build(panel);
        Panels.IsVisible = false;
        Expanded.IsVisible = true;
    }

    /// <summary>Puts the expanded panel back in the layout.</summary>
    public void Restore()
    {
        Expanded.IsVisible = false;
        ExpandedPanel.Content = null;
        Panels.IsVisible = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && Expanded.IsVisible)
        {
            Restore();
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    // keys for the panels are held, those for the work shown go through, and Tab goes from the panels to it
    private void HeldKey(object? sender, KeyEventArgs e)
    {
        if (Holds(e) && e.Key == Key.Tab)
        {
            ShownWork.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.IsEffectivelyVisible)?.Focus(NavigationMethod.Tab);
        }
        Held(sender, e);
    }

    private void Held(object? sender, RoutedEventArgs e) => e.Handled |= Holds(e);

    private bool Holds(RoutedEventArgs e) => HeldForWork.IsVisible && !(e.Source is Visual source && ShownWork.IsVisualAncestorOf(source));

    private void RestoreClicked(object? sender, RoutedEventArgs e) => Restore();

    // the layout in use, or with a choice, that layout
    private void Lay(ProjectViewModel? project, LayoutChoice? choice)
    {
        Restore();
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
        project.Panels?.ReleaseCopiesBut(ProjectDockFactory.Dockables(layout).Select(d => d.Id).ToHashSet(StringComparer.Ordinal));
        foreach (var tab in project.Kept)
        {
            factory.Keep(layout, tab);
        }
        factory.Shown(layout);
        var kept = Observable.FromEventPattern<NotifyCollectionChangedEventHandler, NotifyCollectionChangedEventArgs>(
                h => ((INotifyCollectionChanged)project.Kept).CollectionChanged += h, h => ((INotifyCollectionChanged)project.Kept).CollectionChanged -= h)
            .SelectMany(e => e.EventArgs.NewItems?.OfType<TraitsTab>() ?? []);
        _requests = StableCompositeDisposable.Create(
            project.Workspaces is { } workspaces ? workspaces.WhenAnyValue(w => w.Current).Skip(1).Subscribe(_ => factory.Name(layout)) : Disposable.Empty,
            kept.Subscribe(tab => factory.SetActiveDockable(factory.Keep(layout, tab))),
            project.ResetLayout.Subscribe(_ => Lay(project, project.Layouts.Default)),
            project.ApplyLayout.Subscribe(c => Lay(project, c)),
            project.ShowPanel.Subscribe(id => factory.Show(layout, id)),
            project.ShowTraits.Subscribe(tab => factory.ShowTraits(layout, tab)),
            project.NewPanel.Subscribe(kind => factory.Copy(layout, kind)),
            project.References?.AskBase.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new PickRecordWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))) ?? Disposable.Empty,
            project.AskNewRecord.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new NewRecordWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskCreateOutfits.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new CreateOutfitsWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskAddToLootLists.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new AddToLootListsWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.Layers.AskName.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new EditValueWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.Layers.AskRetype.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new ConfirmWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.Layers.AskDeleteBuilt.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new ConfirmWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskChooseFaces.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner ? await new ConfirmWindow(context.Input).ShowDialog<bool?>(owner).ConfigureAwait(true) : null)),
            project.AskFaceFrom.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner ? await new NpcAppearance.NpcDonorWindow(context.Input).ShowDialog<Core.NpcAppearance.NpcDonor?>(owner).ConfigureAwait(true) : null)),
            project.AskClearEdits.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new ConfirmWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskLayer.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new LayerOfferWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.Links.AskForm.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new PickRecordWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.Links.AskScope.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new ReplaceScopeWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.ShowLayerEdits.RegisterHandler(async context =>
            {
                if (TopLevel.GetTopLevel(this) is Window owner)
                {
                    await new LayerEditsWindow(context.Input).ShowDialog(owner).ConfigureAwait(true);
                }
                context.SetOutput(Unit.Default);
            }),
            project.AskRerunKeep.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new ConfirmWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.ShowRunResult.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new RecipeRunResultWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskRunRecipes.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new RunRecipesWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskFollowOns.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new FollowOnsWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskSynthesisTools.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new Synthesis.SynthesisToolsWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskSynthesisPatcher.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new Synthesis.SynthesisPickerWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskSynthesisSettings.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new Synthesis.SynthesisSettingsWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskSynthesisSource.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new ConfirmWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskSynthesisWrites.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new ConfirmWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.BuiltMod.NewMod.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new ConfirmWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskBehaviors.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new Pandora.PandoraWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskLips.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new LipSync.LipWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskSynth.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new VoiceSynth.SynthWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskPrevis.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new Previsibine.PrevisWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskRestoredFields.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new RestoredFields.RestoredFieldsWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskDynDolod.Settings.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new DynDolod.LodWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskDynDolod.Terrain.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new DynDolod.TerrainWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskDynDolod.Grass.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new DynDolod.GrassWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskDynDolod.EasyLodF4.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new DynDolod.EasyLodF4Window(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskDynDolod.Lodlite.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new DynDolod.LodliteWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskDynDolod.Message.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner ? await new DynDolod.LodQuestionWindow(context.Input).ShowDialog<string?>(owner).ConfigureAwait(true) : null)),
            project.AskPrograms.Programs.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner ? await new CustomPrograms.ProgramsWindow(context.Input).ShowDialog<bool?>(owner).ConfigureAwait(true) : null)),
            project.AskPrograms.Unknown.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new ConfirmWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskPrograms.Plugins.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new CustomPrograms.PluginUsesWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskPgPatcher.Settings.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new PgPatcher.PgPatcherWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true))),
            project.AskProgram.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner ? await new Tools.ToolProgramWindow(context.Input).ShowDialog<string?>(owner).ConfigureAwait(true) : null)),
            project.AskBuildBelow.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner ? await new Tools.BuildBelowWindow(context.Input).ShowDialog<bool?>(owner).ConfigureAwait(true) : null)),
            project.BuiltMod.Folder.RegisterHandler(async context =>
            {
                var picked = TopLevel.GetTopLevel(this)?.StorageProvider is { } folders
                    ? await folders.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = Strings.BuiltModPickFolder }).ConfigureAwait(true) : [];
                context.SetOutput(picked is [var folder, ..] ? folder.TryGetLocalPath() : null);
            }),
            project.ShowNotice.RegisterHandler(async context =>
            {
                if (TopLevel.GetTopLevel(this) is Window owner)
                {
                    await new NoticeListWindow(context.Input).ShowDialog(owner).ConfigureAwait(true);
                }
                context.SetOutput(Unit.Default);
            }),
            project.SaveLayout.RegisterHandler(context =>
            {
                if (project.Layouts.PathOf(context.Input) is { } path && Panels.Layout is IRootDock current)
                {
                    LayoutStore.Write(current, path);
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
