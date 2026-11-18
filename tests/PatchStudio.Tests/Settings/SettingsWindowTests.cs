// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Settings;
using PatchStudio.Resources;
using PatchStudio.Settings;
using PatchStudio.ViewModels.Patchers;
using PatchStudio.ViewModels.Settings;
using PatchStudio.Views.Settings;
using Shouldly;
using BindingErrors = PatchStudio.Tests.Views.BindingErrors;

namespace PatchStudio.Tests.Settings;

public sealed class SettingsWindowTests
{
    [Fact]
    public Task ShowsThePatchersPageWhoseChecksSaveAsTheyAreMade() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var tree = new TempTree();
        var path = tree.Path("settings.xml");
        var patchers = new PatchersViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), CoreSettings.Load(path));
        var window = new SettingsWindow { ViewModel = new SettingsViewModel([patchers]) };
        var kid = BuiltPatchers.Get("kid").Manifest;

        window.Show();
        await Ui.Until(() => Texts(window).Contains(Strings.PatchersTitle) && BuiltPatchers.All.All(p => Texts(window).Contains(p.Manifest.Name)), "the patchers page on screen")
            .ConfigureAwait(true);
        window.GetVisualDescendants().OfType<CheckBox>().Single(c => AutomationName(c) == kid.Name).IsChecked = false;
        CoreSettings.Load(path).DisabledPatchers.ShouldBe([kid.Id]);
        window.ViewModel!.Close.Execute().Subscribe();
        await Ui.Until(() => !window.IsVisible, "the dialog to close").ConfigureAwait(true);

        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task OpensOnTheGeneralPageWhoseCheckSavesAsItIsMade() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var tree = new TempTree();
        var path = tree.Path("gui.xml");
        var patchers = new PatchersViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), CoreSettings.Load(tree.Path("settings.xml")));
        var window = new SettingsWindow { ViewModel = new SettingsViewModel([new GeneralViewModel(GuiSettings.Load(path)), patchers]) };

        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<CheckBox>().Any(c => Equals(c.Content, Strings.SettingsReopenLastProject)), "the general page on screen")
            .ConfigureAwait(true);
        Texts(window).ShouldContain(Strings.PatchersTitle);
        window.GetVisualDescendants().OfType<CheckBox>().Single(c => Equals(c.Content, Strings.SettingsReopenLastProject)).IsChecked = false;
        GuiSettings.Load(path).ReopenLastProject.ShouldBeFalse();
        window.GetVisualDescendants().OfType<ComboBox>().Single(c => c.Name == "PreviewSex").SelectedIndex = 1;
        GuiSettings.Load(path).PreviewSex.ShouldBe(MaleFemaleGender.Female);
        window.FindControl<ListBox>("Pages")!.SelectedIndex = 1;
        await Ui.Until(() => BuiltPatchers.All.All(p => Texts(window).Contains(p.Manifest.Name)), "the patchers page on screen").ConfigureAwait(true);
        window.Close();

        errors.Logged.ShouldBeEmpty();
    });

    private static List<string?> Texts(Window window) => [.. window.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text)];

    private static string? AutomationName(Control control) => Avalonia.Automation.AutomationProperties.GetName(control);
}
