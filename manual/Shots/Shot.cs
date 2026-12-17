// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Modlists;
using PatchStudio.Views.Controls;
using PatchStudio.Views.Projects;

namespace PatchStudio.Manual.Shots;

/// <summary>One image of the manual.</summary>
/// <param name="Name">Its file name, without the extension.</param>
/// <param name="Sample">The modlist it is taken over.</param>
/// <param name="Mods">The real mods the modlist has besides the made-up ones.</param>
/// <param name="Arrange">Brings the window to what the image shows.</param>
internal sealed record Shot(string Name, Func<IReadOnlyList<LinkedMod>, SampleGame> Sample, IReadOnlyList<LinkedMod> Mods, Func<Stage, Task> Arrange)
{
    public static IReadOnlyList<Shot> All { get; } =
    [
        new("project-window", SkyrimSample.Create, [], async stage =>
        {
            await stage.Search("cuirass").ConfigureAwait(true);
            await stage.Select(SkyrimSample.Cuirass).ConfigureAwait(true);
        }),
        new("overview", FalloutSample.Create, [LinkedMod.Fis, LinkedMod.FallUIIcons, LinkedMod.FallUIInventory, LinkedMod.ComplexSorter], async stage =>
        {
            await stage.Search("caravan").ConfigureAwait(true);
            await stage.SelectAll(FalloutSample.Outfit, "Caravan Hand Coveralls", "Caravan Chest Piece").ConfigureAwait(true);
            await Show3D(stage).ConfigureAwait(true);
            await stage.ScrollTo("FallUI Item Sorter (FIS)").ConfigureAwait(true);
            await stage.OpenDropDown("FallUI Item Sorter (FIS)").ConfigureAwait(true);
        }),
        new("first-patch-modlist", SkyrimSample.Create, [], async stage =>
        {
            await stage.ShowModlistPicker().ConfigureAwait(true);
            stage.Marks.Step(2, stage.Shown<ListBoxItem>(i => i.IsSelected));
            stage.Marks.Step(3, stage.Shown<Button>(b => Equals(b.Content, Strings.Choose)));
        }),
        new("first-patch-select", SkyrimSample.Create, [], async stage =>
        {
            await Boots(stage).ConfigureAwait(true);
            await Show3D(stage).ConfigureAwait(true);
            stage.Marks.Step(1, stage.Records.GetVisualDescendants().OfType<SearchComboBox>().First());
            stage.Marks.Step(2, stage.Records.FindControl<TextBox>("Search")!);
            stage.Marks.Step(3, stage.Shown<DataGridRow>(r => r.DataContext == stage.Project.Records!.Selected));
        }),
        new("first-patch-trait", SkyrimSample.Create, [], async stage =>
        {
            await Boots(stage).ConfigureAwait(true);
            var material = await stage.Choose("Armor material", "Leather").ConfigureAwait(true);
            await stage.ScrollTo("Vanilla").ConfigureAwait(true);
            stage.Marks.Outline(material);
            stage.Marks.Crop(material.FindAncestorOfType<TraitsDocumentView>()!);
        }),
        new("first-patch-export", SkyrimSample.Create, [], async stage =>
        {
            await Boots(stage).ConfigureAwait(true);
            await stage.Choose("Armor material", "Leather").ConfigureAwait(true);
            await stage.ShowExport("/home/you/Documents/PatchStudio/My Patch", "My Patch").ConfigureAwait(true);
            stage.Marks.Step(2, stage.Shown<TextBox>(t => AutomationProperties.GetName(t) == Strings.ExportName));
            stage.Marks.Step(3, stage.Shown<TextBox>(t => AutomationProperties.GetName(t) == Strings.ExportFolder));
            stage.Marks.Outline(stage.Shown<Button>(b => Equals(b.Content, Strings.ExportModFolder)));
            stage.Marks.Step(4, stage.Shown<Button>(b => Equals(b.Content, Strings.ExportRun)));
        }),
        new("model-3d", SkyrimSample.Create, [], async stage =>
        {
            await Hunter(stage).ConfigureAwait(true);
            await Show3D(stage).ConfigureAwait(true);
        }),
        new("panels-menu", SkyrimSample.Create, [], async stage =>
        {
            await Hunter(stage).ConfigureAwait(true);
            await stage.OpenMenu(Strings.MenuView, Strings.MenuPanels).ConfigureAwait(true);
        }),
        new("record-filters", SkyrimSample.Create, [], async stage =>
        {
            await Hunter(stage).ConfigureAwait(true);
            stage.OpenRecordsFlyout("FiltersButton");
            await stage.Unfold(Strings.ChipRace).ConfigureAwait(true);
            stage.Marks.Outline(stage.Records.FindControl<Button>("FiltersButton")!);
            stage.Marks.Crop(stage.Records, stage.Shown<ScrollViewer>(v => v.Name == "FacetScroll"));
        }),
        new("record-list", SkyrimSample.Create, [], async stage =>
        {
            await stage.Filter("kw:ArmorLight").ConfigureAwait(true);
            await stage.Filter("-slot:37").ConfigureAwait(true);
            await stage.Select(SkyrimSample.Tunic).ConfigureAwait(true);
            var records = stage.Records;
            stage.Marks.Crop([
                records.GetVisualDescendants().OfType<SearchComboBox>().First(),
                records.FindControl<DropDownButton>("ViewOptions")!,
                records.FindControl<ItemsControl>("FilterChips")!,
                .. records.GetVisualDescendants().OfType<DataGridRow>().Where(r => r.IsVisible),
            ]);
        }),
        new("record-menu", SkyrimSample.Create, [], async stage =>
        {
            await Hunter(stage).ConfigureAwait(true);
            stage.OpenRowMenu();
        }),
        new("run-recipes", SkyrimSample.Create, [], async stage =>
        {
            await stage.Search("hunter").ConfigureAwait(true);
            await stage.SelectAll(SkyrimSample.Boots, SkyrimSample.Tunic, SkyrimSample.Hood).ConfigureAwait(true);
            stage.Project.RunRecipesFor.Execute(stage.Project.Records!.SelectedRows).Subscribe();
            await stage.Dialog<RunRecipesWindow>().ConfigureAwait(true);
        }),
        new("layers", SkyrimSample.Create, [], async stage =>
        {
            await Boots(stage).ConfigureAwait(true);
            await stage.Choose("Armor material", "Leather").ConfigureAwait(true);
            var layers = stage.Project.Layers;
            layers.Add.Execute(layers.Targets.Single(t => t.Name.Contains("(KID)", StringComparison.Ordinal))).Subscribe();
            await Stage.Until(() => stage.Project is { Busy.Working: false, Traits.Working: false }, "the KID layer").ConfigureAwait(true);
            await stage.Select(SkyrimSample.Tunic).ConfigureAwait(true);
            await stage.Choose("Armor material", "Leather").ConfigureAwait(true);
            stage.ShowPanel("Layers");
            await stage.Steady<TextBlock>(t => t.Text == Strings.LayersLoadOrder, "the layers").ConfigureAwait(true);
            var view = stage.Shown<LayersView>(_ => true);
            // the panel is mostly empty below its rows
            stage.Marks.Crop([
                .. view.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible),
                stage.Shown<TextBlock>(t => t.Text == Strings.LayersLoadOrder),
            ]);
        }),
        new("modlist-settings", SkyrimSample.Create, [], async stage =>
        {
            await stage.ShowModlistSettings().ConfigureAwait(true);
            stage.Exclude("Balanced Gear");
            // the paths above it are the temporary folder's
            stage.Marks.Crop([
                stage.Shown<TextBox>(t => t.PlaceholderText == Strings.ModsFilter),
                stage.Shown<DataGridColumnHeader>(h => Equals(h.Content, Strings.ColumnNexus)),
                stage.Shown<DataGridRow>(r => r.DataContext is ModRowViewModel { Name: "Balanced Gear" }),
            ]);
        }),
        new("skyui-preview", SkyrimSample.Create, [LinkedMod.SkyUI], async stage =>
        {
            await Hunter(stage).ConfigureAwait(true);
            stage.ShowPanel("Previews");
            await stage.ScrollTo("SkyUI").ConfigureAwait(true);
        }),
        new("fallout-window", FalloutSample.Create, [], async stage =>
        {
            await stage.Search("caravan").ConfigureAwait(true);
            await stage.Select(FalloutSample.Outfit).ConfigureAwait(true);
            await Show3D(stage).ConfigureAwait(true);
        }),
        new("fis-traits", FalloutSample.Create, [LinkedMod.Fis, LinkedMod.FallUIIcons, LinkedMod.FallUIInventory, LinkedMod.ComplexSorter], async stage =>
        {
            await stage.List("Weapon").ConfigureAwait(true);
            await stage.Search("caravan").ConfigureAwait(true);
            await stage.Select(FalloutSample.Rifle).ConfigureAwait(true);
            await stage.Press("Guess").ConfigureAwait(true);
            // the rows a guess fills come after it
            await stage.ScrollTo("Group").ConfigureAwait(true);
            await stage.ScrollTo("FallUI Item Sorter (FIS)").ConfigureAwait(true);
        }),
        new("apply-traits-mixed", SkyrimSample.Create, [], async stage =>
        {
            await stage.Search("hunter").ConfigureAwait(true);
            await stage.SelectAll(SkyrimSample.Boots, SkyrimSample.Hood).ConfigureAwait(true);
            var material = await stage.DropDown("Armor material").ConfigureAwait(true);
            await stage.ScrollTo("Vanilla").ConfigureAwait(true);
            stage.Marks.Outline(material);
            CropEditor(stage, material);
        }),
        new("apply-traits-suggestion", SkyrimSample.Create, [], async stage =>
        {
            await Boots(stage).ConfigureAwait(true);
            await Stage.Until(() => stage.Project.Traits is { Working: false, Suggested.Count: > 0 }, "the suggestions").ConfigureAwait(true);
            var slot = await stage.DropDown("Slot").ConfigureAwait(true);
            await stage.ScrollTo("Vanilla").ConfigureAwait(true);
            var suggested = Formats.Format(Formats.SuggestedTrait, "Armor Boots");
            stage.Marks.Outline(stage.Shown<TextBlock>(t => t.Text == suggested).FindAncestorOfType<StackPanel>()!);
            CropEditor(stage, slot);
        }),
    ];

    // the Editor panel holding this control
    private static void CropEditor(Stage stage, Visual control) => stage.Marks.Crop(control.FindAncestorOfType<TraitsDocumentView>()!);

    private static async Task Hunter(Stage stage)
    {
        await stage.Search("hunter").ConfigureAwait(true);
        await stage.Select(SkyrimSample.Tunic).ConfigureAwait(true);
    }

    private static async Task Boots(Stage stage)
    {
        await stage.Search("hunter").ConfigureAwait(true);
        await stage.Select(SkyrimSample.Boots).ConfigureAwait(true);
    }

    private static async Task Show3D(Stage stage)
    {
        stage.ShowPanel("Mesh3D");
        await Stage.Until(() => stage.Project.Mesh3D is { Working: false, Parts.Count: > 0 }, "the mesh").ConfigureAwait(true);
    }
}
