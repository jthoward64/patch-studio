// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Export;
using PatchStudio.Views.Controls;
using PatchStudio.Views.Export;
using PatchStudio.Views.Projects;
using PatchStudio.Views.Traits;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class ViewBindingTests
{
    [Fact]
    public Task TheRecordListAndTraitsShowALoadedProjectWithoutBindingErrors() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = Armory(out _);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        var window = new Window
        {
            Width = 1400,
            Height = 900,
            Content = new Grid
            {
                ColumnDefinitions = ColumnDefinitions.Parse("*,*"),
                Children = { new RecordListView { DataContext = project.Records }, new TraitsView { DataContext = project.Traits, [Grid.ColumnProperty] = 1 } },
            },
        };

        window.Show();
        await Ui.Until(() => Shows(window, "Plate Cuirass") && Shows(window, "Light"), "the armor and its Traits on screen").ConfigureAwait(true);
        window.Close();

        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task TheTraitsPanelsGlyphButtonsAreNamedFromTheTranslatableStrings() => Headless.Run(async () =>
    {
        using var game = Armory(out _, 32);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        var window = new Window { Width = 1400, Height = 900, Content = new TraitsView { DataContext = project.Traits } };
        var prefix = Strings.SlotRemoveNamed[..Strings.SlotRemoveNamed.IndexOf("{0}", StringComparison.Ordinal)];
        Button? Named() => window.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => AutomationProperties.GetName(b)?.StartsWith(prefix, StringComparison.Ordinal) == true);
        window.Show();

        await Ui.Until(() => Named() is not null, "a slot's remove button", () => string.Join(", ", window.GetVisualDescendants().OfType<Button>().Select(AutomationProperties.GetName))).ConfigureAwait(true);
        ToolTip.GetTip(Named()!).ShouldBe(AutomationProperties.GetName(Named()!));
        Named()!.Command!.Execute(Named()!.CommandParameter);
        await Ui.Until(() => Named() is null && project.Traits!.Record.Slots.Chips.Count == 0, "the slot taken off by its button").ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task TheExportWindowShowsItsPlanWithoutBindingErrors() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = Armory(out var plate);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate])]);
        var export = new ExportViewModel(session, game.Tree.Path("out"), "Out");
        var window = new ExportWindow { ViewModel = export };

        window.Show();
        await Ui.Until(() => export.Plan.CanWrite && export.Plan.Lines.All(l => Shows(window, l)), "the plan on screen").ConfigureAwait(true);
        window.Close();

        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task TheExportWindowsSwitchesChooseZipAndSpriggitAndAZipHidesTheFolder() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = Armory(out var plate);
        var session = SkyrimMo2.Open(game.Write(), Project.Of([]));
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate])]);
        var export = new ExportViewModel(session, game.Tree.Path("out"), "Out");
        var window = new ExportWindow { ViewModel = export };
        window.Show();
        await Ui.Until(() => export.Plan.CanWrite, "the plan").ConfigureAwait(true);
        Segment Segment(string label) => window.GetVisualDescendants().OfType<Segment>().Single(s => Equals(s.Content, label));
        var folder = window.GetVisualDescendants().OfType<TextBox>().Single(t => AutomationProperties.GetName(t) == Strings.ExportFolder);
        folder.IsEffectivelyVisible.ShouldBeTrue();

        Segment(Strings.ExportAsZip).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Segment(Strings.ExportFormatSpriggit).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        (export.Zip, export.AsSpriggit, export.Format).ShouldBe((true, true, Core.Export.ExportFormat.Spriggit));
        (Segment(Strings.ExportAsZip).IsChecked, Segment(Strings.ExportAsFolder).IsChecked).ShouldBe((true, false));
        folder.IsEffectivelyVisible.ShouldBeFalse();
        export.Zip = false;
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        (Segment(Strings.ExportAsFolder).IsChecked, folder.IsEffectivelyVisible).ShouldBe((true, true));
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task AnExportOverHundredsOfPluginsSaysHowManyFilesItWroteAndLeavesTheFormClearOfItsOutcome() => Headless.Run(async () =>
    {
        const int Plugins = 200;
        using var game = new SkyrimMo2("ArmorHeavy");
        var armors = Enumerable.Range(0, Plugins).Select(i => game.Mod($"Armory{i:000}").Armors.AddNew($"Plate{i}").FormKey).ToList();
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", armors)]);
        var folder = game.Tree.Path("out");
        var export = new ExportViewModel(session, folder, "Out");
        var window = new ExportWindow { ViewModel = export };
        var canExport = false;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);

        window.Show();
        await Ui.Until(() => canExport && !export.Working, "export to be ready").ConfigureAwait(true);
        await export.Export.Execute().ToTask().ConfigureAwait(true);
        var message = Formats.Format(Formats.ExportDone, 2, folder); // the plugin and its meta.ini
        await Ui.Until(() => Shows(window, message), "the outcome on screen", () => export.Result ?? "none").ConfigureAwait(true);

        window.FindControl<TextBlock>("ResultText")!.Classes.ShouldContain("success");
        var outcome = window.FindControl<ScrollViewer>("Outcome")!;
        var preview = window.GetVisualDescendants().OfType<ToggleButton>().Single(b => Equals(b.Content, Strings.ExportPreview));
        outcome.Bounds.Height.ShouldBeLessThanOrEqualTo(outcome.MaxHeight);
        var previewBottom = preview.TranslatePoint(new Point(0, preview.Bounds.Height), window)!.Value.Y;
        previewBottom.ShouldBeLessThanOrEqualTo(outcome.TranslatePoint(default, window)!.Value.Y);
        window.Close();
    });

    [Fact]
    public Task TheSlotsAndTypeColumnsShowOnlyForRecordTypesWithThem() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = Armory(out _, 32, 52);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 900, Content = view };
        var columns = view.FindControl<DataGrid>("Records")!.Columns;
        var slots = columns.Single(c => (string)c.Tag! == "Slots");
        var type = columns.Single(c => (string)c.Tag! == "Type");

        window.Show();
        await Ui.Until(() => Shows(window, "32, 52") && Shows(window, "Light armor"), "the armor's slots and type on screen").ConfigureAwait(true);
        slots.IsVisible.ShouldBeTrue();
        type.IsVisible.ShouldBeTrue();
        // the filters count what the rows hold once they are listed
        await Ui.Until(() => records.Filters.OffersOf(ViewModels.Projects.Filters.FilterKinds.Uses).Count > 0, "the slots on offer").ConfigureAwait(true);
        records.Filters.OffersOf(ViewModels.Projects.Filters.FilterKinds.Uses).Count.ShouldBe(32 + Core.Records.BipedSlotGroups.For(Mutagen.Bethesda.GameRelease.SkyrimSE).Count);
        records.Kind = records.Kinds.Single(k => k.Name == "Weapon");
        slots.IsVisible.ShouldBeFalse();
        type.IsVisible.ShouldBeTrue();
        records.Kind = records.Kinds.Single(k => k.Name == "Book");
        type.IsVisible.ShouldBeFalse();
        records.Kind = records.Kinds.Single(k => k.Name == "Armor");
        slots.IsVisible.ShouldBeTrue();
        type.IsVisible.ShouldBeTrue();
        window.Close();

        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task TheLayersPanelAndTheProjectPageShowWithoutBindingErrors() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = Armory(out _);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Layers.Sections.Count > 0, "the layers").ConfigureAwait(true);
        var panel = new Window { Content = new LayersView { DataContext = project.Layers }, Width = 400, Height = 400 };
        var page = new Window { Content = new PatchStudio.Views.Settings.ProjectSettingsView { DataContext = new PatchStudio.ViewModels.Settings.ProjectSettingsViewModel(project) }, Width = 600, Height = 400 };

        panel.Show();
        page.Show();
        await Ui.Until(() => Shows(panel, "Test") && Shows(page, Strings.SettingsNoRetiredIds), "the layer and the project page on screen").ConfigureAwait(true);
        panel.Close();
        page.Close();

        errors.Logged.ShouldBeEmpty();
    });

    private static bool Shows(Window window, string text) => window.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == text);

    // a heavy-or-light armor wrongly keyworded light, in the slots given
    private static SkyrimMo2 Armory(out FormKey plate, params int[] slots)
    {
        var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var armor = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        armor.Name = "Plate Cuirass";
        armor.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorLight"))];
        if (slots.Length > 0)
        {
            armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = (BipedObjectFlag)Contract.BipedSlotFlags.Of(slots) };
        }
        plate = armor.FormKey;
        return game;
    }
}
