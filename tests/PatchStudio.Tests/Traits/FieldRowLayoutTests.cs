// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using PatchStudio.Contract.Layout;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Traits;
using PatchStudio.ViewModels.Traits.Layout;
using PatchStudio.Views.Controls;
using PatchStudio.Views.Projects;
using PatchStudio.Views.Traits;
using Shouldly;
using BindingErrors = PatchStudio.Tests.Views.BindingErrors;

namespace PatchStudio.Tests.Traits;

/// <summary>The Traits panel's fields beside their labels: one label column for the whole panel, and rows spaced apart.</summary>
public sealed class FieldRowLayoutTests
{
    [Fact]
    public Task ACellsLinksStartInOneColumnAndStandApartHoweverLongTheirLabels() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = new SkyrimMo2();
        var mod = game.Mod("Hamlet");
        var inn = new Cell(mod) { EditorID = "Inn", Flags = Cell.Flag.IsInteriorCell };
        mod.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [inn] }] });
        mod.Armors.AddNew("Filler");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Kinds.Count > 0, "the project to open").ConfigureAwait(true);
        project.Records!.Kind = project.Records.Kinds.Single(k => k.Name == "Cell");
        await Ui.Until(() => project.Records.Rows.Count == 1, "the cell to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records.Rows.Single());
        var window = Show(project);
        int Applying() => project.Traits!.Record.Links.Count(l => l.Applies);
        await Ui.Until(() => Applying() >= 3 && Links(window).Count == Applying(), "the cell's links on screen", () => $"{Links(window).Count} of {Applying()} shown").ConfigureAwait(true);

        var links = Links(window);
        links.Select(l => Left(window, l)).Distinct().ShouldHaveSingleItem();
        foreach (var (above, below) in links.Zip(links.Skip(1)))
        {
            (Top(window, below) - Bottom(window, above)).ShouldBe(6, 0.5);
        }
        var longest = window.GetVisualDescendants().OfType<FieldRow>().Where(r => r.IsEffectivelyVisible && r.Label is not null)
            .Select(r => r.GetVisualDescendants().OfType<TextBlock>().First(t => t.Name == "PART_Label")).MaxBy(t => t.DesiredSize.Width)!;
        longest.DesiredSize.Width.ShouldBeGreaterThan(108);
        // the column is the longest label and the 8 pixels after it, no more
        (Left(window, links[0]) - (Left(window, longest) + longest.Bounds.Width)).ShouldBe(8, 0.5);
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task AnArmorsRecordFieldsAndItsTraitSelectsShareOneColumn() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        game.Mod("Armory").Armors.AddNew("Plate").Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorLight"))];
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        var window = Show(project);
        await Ui.Until(() => Weight(window) is { IsEffectivelyVisible: true } && Name(window) is { IsEffectivelyVisible: true }, "the name field and the weight class on screen").ConfigureAwait(true);

        Left(window, Weight(window)!).ShouldBe(Left(window, Name(window)!), 0.5);
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task TheRuleEditorsChipRowsKeepItsWiderLabels() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Ring");
        var modlist = game.Write();
        using var editor = await RuleEditorViewModel.OpenAsync(SkyrimMo2.Open(modlist, new Project(modlist.Id, [])), "Armor", null, _ => 0).ConfigureAwait(true);
        var window = new RuleEditorWindow(editor);
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<FieldRow>().Any(r => r.IsEffectivelyVisible), "the chip rows on screen").ConfigureAwait(true);

        window.GetVisualDescendants().OfType<FieldRow>().Where(r => r.IsEffectivelyVisible)
            .Select(r => r.GetVisualDescendants().OfType<DockPanel>().First(t => t.Name == "PART_LabelArea").Bounds.Width).ShouldAllBe(w => w >= 170);
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task AFieldRefiningASelectIsMarkedBesideItsLabelAndStillStartsInTheSharedColumn() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var patcher = new FakePatcher(
            "Cuts",
            [new FakeTrait("long", _ => [], exclusiveGroup: "length"), new FakeTrait("short", _ => [], exclusiveGroup: "length"),
             new FakeTrait("split", _ => [], exclusiveGroup: "hem"), new FakeTrait("plain", _ => [], exclusiveGroup: "hem")],
            layout: new TraitSection(null, [new TraitSelect("Length", ["long", "short"], Refinement: new TraitSelect("Hem", ["split", "plain"]))]));
        using var panel = await TraitsWindow.Show(patcher).ConfigureAwait(true);
        FieldRow? Row(string label) => panel.Window.GetVisualDescendants().OfType<FieldRow>().FirstOrDefault(r => r.Label == label && r.IsEffectivelyVisible);
        await Ui.Until(() => Row("Length") is not null && Row("Hem") is not null, "both selects on screen").ConfigureAwait(true);

        TextBlock Marker(FieldRow row) => row.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PART_Marker");
        (Marker(Row("Hem")!).IsEffectivelyVisible, Marker(Row("Hem")!).Text).ShouldBe((true, "↳"));
        Marker(Row("Length")!).IsEffectivelyVisible.ShouldBeFalse();
        Marker(Row("Hem")!).Foreground.ShouldBe(Row("Hem")!.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PART_Label").Foreground);
        Avalonia.Automation.AutomationProperties.GetAccessibilityView(Marker(Row("Hem")!)).ShouldBe(Avalonia.Automation.AccessibilityView.Raw);
        Left(panel.Window, Field(Row("Hem")!)).ShouldBe(Left(panel.Window, Field(Row("Length")!)), 0.5);
        var (marker, label) = (Marker(Row("Hem")!), Label(Row("Hem")!));
        (Left(panel.Window, label) - (Left(panel.Window, marker) + marker.Bounds.Width)).ShouldBe(4, 0.5);
        // the marker widens the column by itself and its gap, and the field still follows 8 pixels after the label
        (Left(panel.Window, Field(Row("Hem")!)) - (Left(panel.Window, label) + label.Bounds.Width)).ShouldBe(8, 0.5);
        Left(panel.Window, Label(Row("Length")!)).ShouldBe(Left(panel.Window, marker), 0.5);
        errors.Logged.ShouldBeEmpty();
    });

    private static TextBlock Label(FieldRow row) => row.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PART_Label");

    private static ContentPresenter Field(FieldRow row) => row.GetVisualDescendants().OfType<ContentPresenter>().First(p => p.Name == "PART_ContentPresenter");

    private static Window Show(ProjectViewModel project)
    {
        var window = new Window { Width = 800, Height = 900, Content = new TraitsView { DataContext = project.Traits } };
        window.Show();
        return window;
    }

    private static List<SearchComboBox> Links(Window window) =>
        [.. window.GetVisualDescendants().OfType<SearchComboBox>().Where(c => c.DataContext is RecordLinkViewModel && c.IsEffectivelyVisible).OrderBy(c => Top(window, c))];

    private static SearchComboBox? Weight(Window window) =>
        window.GetVisualDescendants().OfType<SearchComboBox>().FirstOrDefault(c => c.FindAncestorOfType<FieldRow>() is { Label: "Weight class" } && c.DataContext is TraitDropdownViewModel);

    private static TextBox? Name(Window window) =>
        window.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => Avalonia.Automation.AutomationProperties.GetName(t) == Strings.EditName);

    private static double Left(Visual window, Visual control) => control.TranslatePoint(default, window)!.Value.X;

    private static double Top(Visual window, Visual control) => control.TranslatePoint(default, window)!.Value.Y;

    private static double Bottom(Visual window, Visual control) => Top(window, control) + control.Bounds.Height;
}
