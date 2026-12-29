// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Settings;
using PatchStudio.Resources;
using PatchStudio.Settings;
using PatchStudio.ViewModels.Modlists;
using PatchStudio.ViewModels.Patchers;
using PatchStudio.ViewModels.Settings;
using PatchStudio.Views.Settings;
using Shouldly;
using BindingErrors = PatchStudio.Tests.Views.BindingErrors;

namespace PatchStudio.Tests.Settings;

public sealed class SettingsWindowTests
{
    [Fact]
    public Task ChangesOnEveryPageAreKeptOnlyOnceAppliedAndOkCloses() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var tree = new TempTree();
        var (gui, core) = (tree.Path("gui.xml"), tree.Path("settings.xml"));
        var patchers = new PatchersViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), CoreSettings.Load(core));
        using var settings = new SettingsViewModel([new GeneralViewModel(GuiSettings.Load(gui), new CachesViewModel(tree.Path("cache"), () => { })), patchers]);
        var window = new SettingsWindow { ViewModel = settings };
        var kid = BuiltPatchers.Get("kid").Manifest;
        var okt = BuiltPatchers.Get("outfit").Manifest;
        bool? canApply = null;
        using var watch = settings.Apply.CanExecute.Subscribe(c => canApply = c);

        window.Show();
        await Ui.Until(() => Controls<CheckBox>(window).Any(c => Equals(c.Content, Strings.SettingsReopenLastProject)), "the general page on screen").ConfigureAwait(true);
        canApply.ShouldBe(false);
        Controls<CheckBox>(window).Single(c => Equals(c.Content, Strings.SettingsReopenLastProject)).IsChecked = false;
        Controls<ComboBox>(window).Single(c => c.Name == "PreviewSex").SelectedIndex = 1;
        window.FindControl<ListBox>("Pages")!.SelectedIndex = 1;
        await Ui.Until(() => BuiltPatchers.All.All(p => Texts(window).Contains(p.Manifest.Name)), "the patchers page on screen").ConfigureAwait(true);
        Controls<CheckBox>(window).Single(c => AutomationName(c) == kid.Name).IsChecked = false;
        Controls<CheckBox>(window).Single(c => AutomationName(c) == Formats.Format(Formats.PatcherSuggestionsName, okt.Name)).IsChecked = false;
        Controls<CheckBox>(window).Single(c => Equals(c.Content, Strings.PatchersMeshShape)).IsChecked = true;
        await Ui.Until(() => !Controls<CheckBox>(window).Single(c => AutomationName(c) == Formats.Format(Formats.PatcherSuggestionsName, kid.Name)).IsEnabled,
            "kid's suggestions greyed out with kid off").ConfigureAwait(true);
        Texts(window).ShouldContain(Strings.PatchersMeshShapeHint);

        File.Exists(gui).ShouldBeFalse();
        File.Exists(core).ShouldBeFalse();
        canApply.ShouldBe(true);
        (await settings.Apply.Execute().ToTask().ConfigureAwait(true)).ShouldBeTrue();
        GuiSettings.Load(gui).ReopenLastProject.ShouldBeFalse();
        GuiSettings.Load(gui).PreviewSex.ShouldBe(MaleFemaleGender.Female);
        CoreSettings.Load(core).DisabledPatchers.ShouldBe([kid.Id]);
        CoreSettings.Load(core).QuietPatchers.ShouldBe([okt.Id]);
        CoreSettings.Load(core).MeshShape.ShouldBeTrue();
        canApply.ShouldBe(false);
        settings.IsDirty.ShouldBeFalse();
        await settings.Ok.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !window.IsVisible, "the dialog to close").ConfigureAwait(true);

        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task TheModlistsPageShowsTheModlistsWithoutBindingErrors() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var tree = new TempTree();
        var discovered = Modlist.Discovered(new GameDataFolder(Mutagen.Bethesda.GameRelease.SkyrimSE, tree.Dir("game"), tree.File("plugins.txt")));
        using var modlists = new ModlistsViewModel(tree.Path("modlists.xml"), new StoredModlists([], [], ReadOnly: false), [discovered]);
        using var settings = new SettingsViewModel([modlists]);
        var window = new SettingsWindow { ViewModel = settings };

        window.Show();
        await Ui.Until(() => Texts(window).Contains("Skyrim Special Edition") && Texts(window).Contains(Strings.ModlistsTitle), "the modlists page on screen").ConfigureAwait(true);
        window.Close();

        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task ALongModlistNameEndsInAnEllipsisInsteadOfScrollingTheList() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var name = "A modlist named at such length that no list of modlists has room for all of it";
        var discovered = Modlist.Discovered(new GameDataFolder(Mutagen.Bethesda.GameRelease.SkyrimSE, tree.Dir("game"), tree.File("plugins.txt"))) with { Name = name };
        using var modlists = new ModlistsViewModel(tree.Path("modlists.xml"), new StoredModlists([], [], ReadOnly: false), [discovered]);
        using var settings = new SettingsViewModel([modlists]);
        var window = new SettingsWindow { ViewModel = settings };

        window.Show();
        await Ui.Until(() => Controls<TextBlock>(window).Any(t => t.Text == name && t.Bounds.Width > 0), "the modlist listed").ConfigureAwait(true);
        var list = Controls<TreeView>(window).Single();
        var scroller = list.GetVisualDescendants().OfType<ScrollViewer>().First();
        var label = list.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == name);

        scroller.Extent.Width.ShouldBeLessThanOrEqualTo(scroller.Viewport.Width);
        label.TextLayout.TextLines.ShouldHaveSingleItem().HasCollapsed.ShouldBeTrue();
        window.Close();
    });

    [Fact]
    public Task TheLayoutsPageActsAtOnceOnTheProjectBehindTheDialogAndLeavesNothingToApply() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = new SkyrimMo2();
        using var project = Projects.ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        ViewModels.Projects.LayoutChoice? applied = null;
        using var watch = project.ApplyLayout.Subscribe(c => applied = c);
        var layouts = new LayoutsViewModel(project);
        using var settings = new SettingsViewModel([layouts]);
        var window = new SettingsWindow { ViewModel = settings };
        bool? canApply = null;
        using var watchApply = settings.Apply.CanExecute.Subscribe(c => canApply = c);

        window.Show();
        await Ui.Until(() => Controls<ListBox>(window).Any(l => l.Name == "Layouts" && l.ItemCount == layouts.Layouts.Count), "the layouts on screen").ConfigureAwait(true);
        Texts(window).ShouldContain(Strings.LayoutsDefault);
        layouts.Selected = layouts.Layouts.Single(l => l.Choice == new ViewModels.Projects.LayoutChoice(true, ViewModels.Projects.LayoutLibrary.StackedPreset));
        var use = Controls<Button>(window).Single(b => Equals(b.Content, Strings.LayoutsApply));
        await Ui.Until(() => use.IsEffectivelyEnabled, "a layout to apply").ConfigureAwait(true);
        use.Command!.Execute(null);

        await Ui.Until(() => applied is not null, "the project to be handed the layout").ConfigureAwait(true);
        applied.ShouldBe(new ViewModels.Projects.LayoutChoice(true, ViewModels.Projects.LayoutLibrary.StackedPreset));
        canApply.ShouldBe(false);
        settings.IsDirty.ShouldBeFalse();
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task TurningOffBuildDataAsksBeforeDeletingItAndCancellingAppliesNothingAndKeepsTheDialogOpen() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = new SkyrimMo2();
        using var project = Projects.ProjectSetup.Open(game.Write(), options: SessionOptions.Default with { Caches = game.Tree.Path("caches") });
        await Ui.Until(() => project.Session is not null, "the project to open").ConfigureAwait(true);
        var data = project.Session!.BuildData!;
        Directory.CreateDirectory(data.Of("1"));
        await File.WriteAllBytesAsync(Path.Combine(data.Of("1"), "state.bin"), new byte[3 << 20], TestContext.Current.CancellationToken).ConfigureAwait(true);
        var gui = game.Tree.Path("gui.xml");
        var general = new GeneralViewModel(GuiSettings.Load(gui), new CachesViewModel(game.Tree.Path("cache"), () => { }));
        var page = new ProjectSettingsViewModel(project);
        using var settings = new SettingsViewModel([general, page]);
        var window = new SettingsWindow { ViewModel = settings };
        async Task<Window> Asked()
        {
            await Ui.Until(() => window.OwnedWindows.Count == 1, "the question").ConfigureAwait(true);
            return window.OwnedWindows[0];
        }
        static void Click(Window asked, string label) => Controls<Button>(asked).Single(b => Equals(b.Content, label)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        window.Show();
        settings.Selected = page;
        var size = SizeText.Of(3 << 20);
        await Ui.Until(() => Texts(window).Contains(Formats.Format(Formats.SettingsBuildDataSize, size)), "the size beside the setting").ConfigureAwait(true);
        var box = Controls<CheckBox>(window).Single(c => c.Name == "CacheBuildData");
        box.IsChecked.ShouldBe(true);
        box.IsChecked = false;
        general.ReopenLastProject = false;
        settings.Selected = general;

        var cancelled = settings.Ok.Execute().ToTask();
        var question = await Asked().ConfigureAwait(true);
        settings.Selected.ShouldBe(page);
        await Ui.Until(() => Texts(question).Contains(Formats.Format(Formats.BuildDataDeleteIntro, size)), "what is deleted").ConfigureAwait(true);
        Click(question, Strings.ModlistsCancel);
        (await cancelled.ConfigureAwait(true)).ShouldBeFalse();
        window.IsVisible.ShouldBeTrue();
        (settings.IsDirty, general.IsDirty, File.Exists(gui)).ShouldBe((true, true, false));
        project.Project.CacheBuildData.ShouldBeTrue();
        Directory.Exists(data.Of("1")).ShouldBeTrue();

        var applied = settings.Apply.Execute().ToTask();
        Click(await Asked().ConfigureAwait(true), Strings.BuildDataDeleteConfirm);
        (await applied.ConfigureAwait(true)).ShouldBeTrue();
        await Ui.Until(() => !project.Project.CacheBuildData && page.BuildDataSize.Length == 0, "the setting off and nothing kept").ConfigureAwait(true);
        Directory.Exists(data.Of("1")).ShouldBeFalse();
        (settings.IsDirty, project.IsDirty).ShouldBe((false, true));

        page.CacheBuildData = true;
        (await settings.Apply.Execute().ToTask().ConfigureAwait(true)).ShouldBeTrue();
        await Ui.Until(() => project.Project.CacheBuildData, "the setting on").ConfigureAwait(true);
        page.CacheBuildData = false;
        (await settings.Ok.Execute().ToTask().ConfigureAwait(true)).ShouldBeTrue();
        await Ui.Until(() => !window.IsVisible && !project.Project.CacheBuildData, "the dialog to close without asking").ConfigureAwait(true);
        errors.Logged.ShouldBeEmpty();
    });

    private static List<string?> Texts(Window window) => [.. Controls<TextBlock>(window).Select(t => t.Text)];

    private static IEnumerable<T> Controls<T>(Window window) => window.GetVisualDescendants().OfType<T>();

    private static string? AutomationName(Control control) => Avalonia.Automation.AutomationProperties.GetName(control);
}
