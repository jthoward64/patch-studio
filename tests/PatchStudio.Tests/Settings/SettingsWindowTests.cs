// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Core.Patchers;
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
        Controls<CheckBox>(window).Single(c => Equals(c.Content, Strings.PatchersCoverage)).IsChecked = true;
        await Ui.Until(() => !Controls<CheckBox>(window).Single(c => AutomationName(c) == Formats.Format(Formats.PatcherSuggestionsName, kid.Name)).IsEnabled,
            "kid's suggestions greyed out with kid off").ConfigureAwait(true);
        Texts(window).ShouldContain(Strings.PatchersCoverageHint);

        File.Exists(gui).ShouldBeFalse();
        File.Exists(core).ShouldBeFalse();
        canApply.ShouldBe(true);
        (await settings.Apply.Execute().ToTask().ConfigureAwait(true)).ShouldBeTrue();
        GuiSettings.Load(gui).ReopenLastProject.ShouldBeFalse();
        GuiSettings.Load(gui).PreviewSex.ShouldBe(MaleFemaleGender.Female);
        CoreSettings.Load(core).DisabledPatchers.ShouldBe([kid.Id]);
        CoreSettings.Load(core).QuietPatchers.ShouldBe([okt.Id]);
        CoreSettings.Load(core).Coverage.ShouldBeTrue();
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

    private static List<string?> Texts(Window window) => [.. Controls<TextBlock>(window).Select(t => t.Text)];

    private static IEnumerable<T> Controls<T>(Window window) => window.GetVisualDescendants().OfType<T>();

    private static string? AutomationName(Control control) => Avalonia.Automation.AutomationProperties.GetName(control);
}
