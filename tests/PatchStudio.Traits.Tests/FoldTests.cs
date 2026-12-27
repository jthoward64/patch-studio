// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Layout;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Traits.Layout;
using Shouldly;
using BindingErrors = PatchStudio.Tests.Views.BindingErrors;

namespace PatchStudio.Tests.Traits;

/// <summary>Cards, bands and headings fold away under their titles, and stay as left for the rest of the session.</summary>
public sealed class FoldTests
{
    [Fact]
    public Task AFoldedCardStaysFoldedOnTheNextRecordAndInAKeptTab() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Plate").Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorLight"))];
        armory.Armors.AddNew("Mail").Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorLight"))];
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "both armors listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        await Ui.Until(() => TraitTree.Titled(project.Traits!, "Weight class") is not null, "the weight class card").ConfigureAwait(true);

        TraitTree.Titled(project.Traits!, "Weight class")!.Fold.IsOpen = false;
        project.Traits!.RecordFold.IsOpen = false;
        ProjectSetup.Select(project, project.Records.Rows[1]);
        await Ui.Until(() => project.Traits!.Summary is not null && TraitTree.Titled(project.Traits, "Weight class") is not null, "the other armor's Traits").ConfigureAwait(true);

        TraitTree.Titled(project.Traits!, "Weight class")!.Fold.IsOpen.ShouldBeFalse();
        project.Traits!.RecordFold.IsOpen.ShouldBeFalse();
        await project.Records.KeepTraits.Execute(project.Records.Rows[1]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Kept.Count == 1, "the kept tab").ConfigureAwait(true);
        var kept = project.Kept.Single();
        await Ui.Until(() => TraitTree.Titled(kept.Traits, "Weight class") is not null, "the kept tab's Traits").ConfigureAwait(true);
        TraitTree.Titled(kept.Traits, "Weight class")!.Fold.IsOpen.ShouldBeFalse();
        kept.Traits.RecordFold.IsOpen.ShouldBeFalse();
    });

    [Fact]
    public Task FoldingACardByItsTitleHidesItsTraitsAndAnAdvancedBandStartsFolded() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var patcher = new FakePatcher(
            "Cuts",
            [new FakeTrait("Strapped", _ => []), new FakeTrait("Laced", _ => []), new FakeTrait("Odd", _ => [])],
            layout: new TraitSection(null,
            [
                new TraitSection("Straps", [new TraitCheckboxes(null, ["Strapped", "Laced"])], Card: true),
                new TraitSection("Advanced", [new TraitSection("Rare", [new TraitCheckboxes(null, ["Odd"])], Card: true)], Collapsed: true),
            ]));
        using var panel = await TraitsWindow.Show(patcher).ConfigureAwait(true);
        await Ui.Until(() => Check(panel.Window, "Strapped") is { IsEffectivelyVisible: true }, "the straps on screen").ConfigureAwait(true);

        TraitTree.Titled(panel.Traits, "Advanced").ShouldBeOfType<TraitBandViewModel>().Fold.IsOpen.ShouldBeFalse();
        (Check(panel.Window, "Odd")?.IsEffectivelyVisible ?? false).ShouldBeFalse();
        Toggle(panel.Window, "Straps").IsChecked = false;
        await Ui.Until(() => Check(panel.Window, "Strapped") is not { IsEffectivelyVisible: true }, "the straps folded away").ConfigureAwait(true);
        TraitTree.Titled(panel.Traits, "Straps")!.Fold.IsOpen.ShouldBeFalse();
        Toggle(panel.Window, "Advanced").IsChecked = true;
        await Ui.Until(() => Check(panel.Window, "Odd") is { IsEffectivelyVisible: true }, "the advanced band opened").ConfigureAwait(true);
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task ALayoutWithoutCardsShowsAsOneCardWithoutATitleOfItsOwn() => Headless.Run(async () =>
    {
        var patcher = new FakePatcher("Cuts", [new FakeTrait("Strapped", _ => [])], layout: new TraitSection(null, [new TraitCheckboxes("Straps", ["Strapped"])]));
        using var panel = await TraitsWindow.Show(patcher).ConfigureAwait(true);
        await Ui.Until(() => panel.Traits.Layouts.Count == 1 && panel.Traits.Layouts[0].Root is not null, "the layout").ConfigureAwait(true);

        var card = panel.Traits.Layouts[0].Root.ShouldBeOfType<TraitCardViewModel>();
        card.Name.ShouldBeNull();
        card.Children.ShouldHaveSingleItem().ShouldBeOfType<TraitSectionViewModel>().Children.ShouldHaveSingleItem().ShouldBeOfType<TraitChecksViewModel>().Name.ShouldBe("Straps");
    });

    private static CheckBox? Check(Window window, string label) =>
        window.GetVisualDescendants().OfType<CheckBox>().FirstOrDefault(c => c.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == label));

    private static ToggleButton Toggle(Window window, string title) =>
        window.GetVisualDescendants().OfType<ToggleButton>().Single(t => t is not CheckBox && t is not RadioButton && AutomationProperties.GetName(t) == title);
}
