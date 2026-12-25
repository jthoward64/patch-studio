// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Reactive.Linq;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media.Imaging;
using Avalonia.Rendering.Composition;
using Avalonia.Styling;
using Avalonia.VisualTree;
using PatchStudio.Core.Patchers;
using PatchStudio.ViewModels;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Export;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Modlists;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Traits.Layout;
using PatchStudio.Views;
using PatchStudio.Views.Controls;
using PatchStudio.Views.Export;
using PatchStudio.Views.Models;
using PatchStudio.Views.Projects;
using PatchStudio.Views.Settings;

namespace PatchStudio.Manual.Shots;

/// <summary>The app's main window with a new project open over the sample modlist, its settings in a folder of their own.</summary>
internal sealed class Stage : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan Between = TimeSpan.FromMilliseconds(250);

    // equal frames in a row before a window counts as finished drawing
    private const int Settled = 4;

    private readonly SampleGame _modlist;
    private readonly MainWindow _window;
    private readonly UserData _data;

    // what the picture is of
    private Window _pictured;

    private Stage(SampleGame game)
    {
        _modlist = game;
        var modlist = _modlist.Write();
        _data = new UserData(_modlist.Settings("modlists.xml"), _modlist.Settings("settings.xml"), _modlist.Settings("gui.xml"), () => [modlist]);
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), _data);
        _window = new MainWindow { ViewModel = main, Width = 1400, Height = 900, RequestedThemeVariant = ThemeVariant.Dark };
        _pictured = _window;
    }

    /// <summary>What to draw over the picture once it is taken.</summary>
    public Marks Marks { get; } = new();

    public ProjectViewModel Project => _window.ViewModel!.Project!;

    public MainWindowViewModel Main => _window.ViewModel!;

    public Window Window => _window;

    public static async Task<Stage> Open(Func<SampleGame> sample)
    {
        var stage = new Stage(sample());
        try
        {
            await stage.OpenProject().ConfigureAwait(true);
            return stage;
        }
        catch
        {
            stage.Dispose();
            throw;
        }
    }

    private async Task OpenProject()
    {
        _window.Show();
        await Until(() => _window.IsLoaded, "the window").ConfigureAwait(true);
        var main = _window.ViewModel!;
        // over the window's own dialogs, as the handler registered last answers first
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(Path.Combine(_modlist.Projects, context.Input)));
        main.AskToSave.RegisterHandler(context => context.SetOutput(false));
        main.NewProject.Execute().Subscribe();
        await Until(() => main.Project is { Session: not null, Records.Kinds.Count: > 0 }, "the project").ConfigureAwait(true);
        var records = Project.Records!;
        records.Kind ??= records.Kinds.Single(k => k.Name == "Armor");
        await Until(() => records is { Status: null, ListSettled: true, Rows.Count: > 0 }, "the records").ConfigureAwait(true);
        await Until(() => _window.GetVisualDescendants().OfType<DataGridRow>().Any(r => r is { IsLoaded: true, IsEffectivelyVisible: true } && r.FindAncestorOfType<RecordListView>() is not null), "the record list").ConfigureAwait(true);
    }

    /// <summary>Lists another kind of record.</summary>
    public async Task List(string kind)
    {
        var records = Project.Records!;
        records.Kind = records.Kinds.Single(k => k.Name == kind);
        await Until(() => records is { Status: null, ListSettled: true, Rows.Count: > 0 }, $"the {kind} records").ConfigureAwait(true);
    }

    /// <summary>Types a search into the record list.</summary>
    public async Task Search(string text)
    {
        var records = Project.Records!;
        var all = records.Rows.Count;
        records.Search = text;
        await Until(() => records.ListSettled && records.Rows.Count > 0 && records.Rows.Count < all, $"the search for {text}").ConfigureAwait(true);
    }

    /// <summary>Adds a filter typed into the search, as Enter does.</summary>
    public async Task Filter(string text)
    {
        var records = Project.Records!;
        var chips = records.Filters.Chips.Count;
        records.Search = text;
        await records.SubmitSearch().ConfigureAwait(true);
        await Until(() => records.ListSettled && records.Filters.Chips.Count > chips && records.Rows.Count > 0, $"the filter {text}").ConfigureAwait(true);
    }

    /// <summary>Chooses a kind in the open Filters menu, once it has its values.</summary>
    public async Task ChooseFilter(string title)
    {
        var flyout = Project.Records!.Filters.Flyout;
        var section = flyout.Sections.Single(s => s.Title == title);
        await Until(() => section.HasValues, $"the values of {title}").ConfigureAwait(true);
        flyout.Selected = flyout.Entries.Single(e => e.Kinds.Contains(section.Kind));
        await Until(() => !section.Pending, $"the counts of {title}").ConfigureAwait(true);
    }

    /// <summary>Ticks a mod's Exclude box on the settings' Modlists page.</summary>
    public void Exclude(string mod) => Shown<DataGridRow>(r => r.DataContext is ModRowViewModel row && row.Name == mod)
        .GetVisualDescendants().OfType<CheckBox>().Single().IsChecked = true;

    /// <summary>Selects a record by name, as a click in the list does.</summary>
    public async Task Select(string name)
    {
        var records = Project.Records!;
        var row = records.Rows.Single(r => r.Name == name);
        records.SelectedRows = [row];
        records.Selected = row;
        records.ScrollTo(row.Record.FormKey);
        // the Editor keeps the last record's controls until it has this one's
        await Until(
            () => Project.Traits is { Working: false, Summary: not null }
                && _window.GetVisualDescendants().OfType<Views.Projects.TraitsDocumentView>().Any(v => v.GetVisualDescendants().OfType<TextBox>().Any(t => t.Text == name)),
            $"the Traits of {name}").ConfigureAwait(true);
    }

    /// <summary>Selects several records by name, the first being the one shown.</summary>
    public async Task SelectAll(params IReadOnlyList<string> names)
    {
        await Select(names[0]).ConfigureAwait(true);
        var records = Project.Records!;
        records.SelectedRows = [.. names.Select(n => records.Rows.Single(r => r.Name == n))];
        await Until(() => Project.Traits is { Working: false, Summary: not null }, "the Traits of the selection").ConfigureAwait(true);
    }

    /// <summary>Opens the first drop-down under a section's title.</summary>
    public async Task OpenDropDown(string section) => (await DropDown(section).ConfigureAwait(true)).IsDropDownOpen = true;

    /// <summary>The first drop-down under a section's title, once it can be used.</summary>
    public async Task<SearchComboBox> DropDown(string section)
    {
        SearchComboBox? Box() => _window.GetVisualDescendants()
            .SkipWhile(v => v is not TextBlock { IsEffectivelyVisible: true } title || title.Text != section)
            .OfType<SearchComboBox>().FirstOrDefault(b => b is { IsLoaded: true, IsEffectivelyVisible: true, IsEffectivelyEnabled: true });
        await Until(() => Box() is not null, $"a drop-down under {section}").ConfigureAwait(true);
        return Box()!;
    }

    /// <summary>Brings a panel to the front, as the View menu does.</summary>
    public void ShowPanel(string id) => Project.ShowPanel.Execute(id).Subscribe();

    /// <summary>Loads a built-in panel layout and waits for its two 3D views, as View &gt; Load Panel Layout does.</summary>
    public async Task SideBySide()
    {
        Project.ReadLayoutMenu();
        Project.ApplyLayout.Execute(Project.LayoutMenu.Single(l => l.Name == Strings.LayoutPreviews).Choice).Subscribe();
        await Until(() => _window.GetVisualDescendants().OfType<Mesh3DView>().Count(v => v is { IsEffectivelyVisible: true, DataContext: Mesh3DViewModel { Working: false, Parts.Count: > 0 } }) == 2, "both meshes").ConfigureAwait(true);
    }

    /// <summary>Scrolls a panel until the section of this title is at its top, or as near it as the panel scrolls.</summary>
    public async Task ScrollTo(string title)
    {
        TextBlock? Title() => _window.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Text == title && t is { IsLoaded: true, IsArrangeValid: true, IsEffectivelyVisible: true });
        await Until(() => Title() is not null, $"the section {title}").ConfigureAwait(true);
        var scroll = Title()!.FindAncestorOfType<ScrollViewer>()!;
        scroll.Offset = scroll.Offset.WithY(scroll.Offset.Y + Title()!.TranslatePoint(default, scroll)!.Value.Y);
    }

    /// <summary>Folds away the section of this title, as a click on it does.</summary>
    public async Task Fold(string title)
    {
        ToggleButton? Heading() => _window.GetVisualDescendants().OfType<ToggleButton>().FirstOrDefault(b => b.IsEffectivelyVisible && b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == title));
        await Until(() => Heading() is not null, $"the section {title}").ConfigureAwait(true);
        Heading()!.IsChecked = false;
    }

    /// <summary>Presses the button that says this.</summary>
    public async Task Press(string text)
    {
        Button? Button() => _window.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b is { IsEffectivelyVisible: true, IsEffectivelyEnabled: true } && (Equals(b.Content, text) || b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == text)));
        await Until(() => Button() is not null, $"the button {text}").ConfigureAwait(true);
        ((IInvokeProvider)ControlAutomationPeer.CreatePeerForElement(Button()!)).Invoke();
    }

    /// <summary>Opens a menu of the menu bar, and the submenus within it, by what they are called.</summary>
    public async Task OpenMenu(params IReadOnlyList<string> headers)
    {
        ItemsControl menu = _window.GetVisualDescendants().OfType<Menu>().First();
        foreach (var header in headers)
        {
            var item = menu.Items.OfType<MenuItem>().Single(i => Equals(i.Header, header));
            // a submenu opens beside its item, once that has a place
            await Until(() => item is { IsLoaded: true, IsArrangeValid: true }, $"the menu item {header}").ConfigureAwait(true);
            item.Open();
            menu = item;
        }
    }

    /// <summary>Opens the flyout of a button of the record list.</summary>
    public void OpenRecordsFlyout(string button)
    {
        var target = Records.FindControl<Button>(button)!;
        target.Flyout!.ShowAt(target);
    }

    /// <summary>Opens the menu of the selected record's row, under its name.</summary>
    public void OpenRowMenu()
    {
        var name = Project.Records!.Selected!.Name;
        var grid = Records.FindControl<DataGrid>("Records")!;
        var menu = (MenuFlyout)grid.ContextFlyout!;
        // there is no pointer to open it at
        menu.Placement = PlacementMode.BottomEdgeAlignedLeft;
        menu.ShowAt(grid.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == name && t.IsEffectivelyVisible));
    }

    /// <summary>The one control like this showing in what the picture is of.</summary>
    public T Shown<T>(Func<T, bool> like) where T : Control => _pictured.GetVisualDescendants().OfType<T>().Single(c => c.IsEffectivelyVisible && like(c));

    /// <summary>Waits for a control like this to show in what the picture is of.</summary>
    public Task Showing<T>(Func<T, bool> like, string what) where T : Control => Until(() => _pictured.GetVisualDescendants().OfType<T>().Any(c => c.IsEffectivelyVisible && like(c)), what);

    /// <summary>Waits for a control like this to show and stop being made anew, as lists refilled in the background do.</summary>
    public async Task Steady<T>(Func<T, bool> like, string what)
        where T : Control
    {
        T? Found() => _pictured.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c is { IsEffectivelyVisible: true, IsArrangeValid: true } && like(c));
        var (last, since) = (Found(), Stopwatch.StartNew());
        await Until(() =>
        {
            if (Found() is var now && !ReferenceEquals(now, last))
            {
                (last, since) = (now, Stopwatch.StartNew());
            }
            return last is not null && since.Elapsed > 4 * Between;
        }, what).ConfigureAwait(true);
    }

    /// <summary>The record list's panel.</summary>
    public RecordListView Records => _window.GetVisualDescendants().OfType<RecordListView>().Single();

    /// <summary>Picks a Trait in the first drop-down under a section's title, as a click in its list does.</summary>
    public async Task<Control> Choose(string section, string label)
    {
        var box = await DropDown(section).ConfigureAwait(true);
        box.SelectedItem = box.ItemsSource!.OfType<TraitOptionViewModel>().Single(o => o.Label == label);
        await Until(() => box.SelectedItem is TraitOptionViewModel option && option.Label == label && Project is { CanUndo: true, Busy.Working: false, Traits.Working: false }, $"{label} to be picked").ConfigureAwait(true);
        return box;
    }

    /// <summary>Picks an entry that only shows more choices, so edits nothing, in the first drop-down under a section's title.</summary>
    public async Task<Control> Browse(string section, string label)
    {
        var box = await DropDown(section).ConfigureAwait(true);
        box.SelectedItem = box.ItemsSource!.OfType<TraitOptionViewModel>().Single(o => o.Label == label);
        await Until(() => box.SelectedItem is TraitOptionViewModel option && option.Label == label && Project.Traits is { Working: false }, $"{label} to be picked").ConfigureAwait(true);
        return box;
    }

    /// <summary>Takes the picture of the dialog a new project starts with.</summary>
    public async Task ShowModlistPicker()
    {
        var picker = new ModlistPickerViewModel(_data.Library(), _data.Modlists);
        picker.Selected = picker.Choices.Single();
        await Picture(new ModlistPickerWindow { ViewModel = picker }).ConfigureAwait(true);
    }

    /// <summary>Takes the picture of the export dialog, once it has its plan.</summary>
    public async Task<ExportViewModel> ShowExport(string folder, string name)
    {
        var export = new ExportViewModel(Project.Session!, folder, name);
        await Picture(new ExportWindow { ViewModel = export }).ConfigureAwait(true);
        await Until(() => !export.Working, "the export plan").ConfigureAwait(true);
        return export;
    }

    /// <summary>Takes the picture of the settings on their Modlists page, once the mods are read.</summary>
    public async Task ShowModlistSettings()
    {
        _window.ViewModel!.OpenSettings.Execute().Subscribe();
        var settings = (await Dialog<SettingsWindow>().ConfigureAwait(true)).ViewModel!;
        var modlists = settings.Pages.OfType<ModlistsViewModel>().Single();
        settings.Selected = modlists;
        await Until(() => modlists.Selected is { IsLoading: false, Mods.Count: > 0 }, "the mods").ConfigureAwait(true);
    }

    /// <summary>Takes the picture of a dialog the app is opening over its window.</summary>
    public async Task<T> Dialog<T>()
        where T : Window
    {
        T? Opened() => _window.OwnedWindows.OfType<T>().FirstOrDefault(w => w.IsLoaded);
        await Until(() => Opened() is not null, "the dialog").ConfigureAwait(true);
        var dialog = Opened()!;
        dialog.RequestedThemeVariant = ThemeVariant.Dark;
        _pictured = dialog;
        return dialog;
    }

    private async Task Picture(Window dialog)
    {
        dialog.RequestedThemeVariant = ThemeVariant.Dark;
        _pictured = dialog;
        dialog.Show(_window);
        await Until(() => dialog.IsLoaded, "the dialog").ConfigureAwait(true);
    }

    public static async Task Until(Func<bool> condition, string what)
    {
        var waited = Stopwatch.StartNew();
        while (!condition())
        {
            if (waited.Elapsed > Patience)
            {
                throw new TimeoutException($"waited {Patience.TotalSeconds} seconds for {what}");
            }
            await Task.Delay(20).ConfigureAwait(true);
        }
    }

    /// <summary>Saves the window as a lossless WebP once it has stopped changing, with its marks.</summary>
    public async Task Save(string path)
    {
        byte[] last = [];
        var (same, waited) = (1, Stopwatch.StartNew());
        while (same < Settled)
        {
            await Task.Delay(Between).ConfigureAwait(true);
            var frame = await Frame().ConfigureAwait(true);
            same = frame.AsSpan().SequenceEqual(last) ? same + 1 : 1;
            last = frame;
            if (waited.Elapsed > Patience)
            {
                throw new TimeoutException($"the window was still changing after {Patience.TotalSeconds} seconds");
            }
        }
        await WriteWebP(path, Marks.Apply(last)).ConfigureAwait(true);
    }

    // the compositor's own picture, which unlike a render target holds what OpenGL controls drew
    private async Task<byte[]> Frame()
    {
        var visual = ElementComposition.GetElementVisual(_pictured)!;
        using var shot = await visual.Compositor.CreateCompositionVisualSnapshot(visual, 1).ConfigureAwait(true);
        using var png = new MemoryStream();
        shot.Save(png, PngBitmapEncoderOptions.Default);
        return png.ToArray();
    }

    // Skia's own encoder has no setting for the compression level, and its lossless files are nearly twice the size
    private static async Task WriteWebP(string path, byte[] png)
    {
        // of a lossless picture, the quality is how hard to look for a smaller file
        var start = new ProcessStartInfo("ffmpeg", ["-v", "error", "-f", "png_pipe", "-i", "-", "-c:v", "libwebp", "-lossless", "1", "-compression_level", "6", "-quality", "100", "-f", "webp", "-y", path])
        {
            RedirectStandardInput = true,
        };
        using var ffmpeg = Process.Start(start)!;
        await using (var input = ffmpeg.StandardInput.BaseStream.ConfigureAwait(true))
        {
            await ffmpeg.StandardInput.BaseStream.WriteAsync(png).ConfigureAwait(true);
        }
        await ffmpeg.WaitForExitAsync().ConfigureAwait(true);
        if (ffmpeg.ExitCode != 0)
        {
            throw new InvalidOperationException($"ffmpeg ended with {ffmpeg.ExitCode} writing {path}");
        }
    }

    public void Dispose()
    {
        _window.Close();
        _modlist.Dispose();
    }
}
