// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Resources;
using PatchStudio.Synthesis;
using PatchStudio.ViewModels.BodySlide;
using PatchStudio.ViewModels.Modlists;
using PatchStudio.Views.Controls;
using PatchStudio.Views.DynDolod;
using PatchStudio.Views.Models;
using PatchStudio.Views.PgPatcher;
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
            // its selected item asks to be brought into view, which scrolls the panel too
            await stage.ScrollTo("FallUI Item Sorter (FIS)").ConfigureAwait(true);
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
            await stage.ScrollPastSuggestions("Vanilla").ConfigureAwait(true);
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
            await stage.ChooseFilter(Strings.ChipRace).ConfigureAwait(true);
            stage.Marks.Outline(stage.Records.FindControl<Button>("FiltersButton")!);
            stage.Marks.Crop(stage.Records, stage.Shown<FacetsView>(_ => true));
        }),
        new("record-list", SkyrimSample.Create, [], async stage =>
        {
            await stage.Filter("playable:").ConfigureAwait(true);
            await stage.Filter("-slot:37").ConfigureAwait(true);
            await stage.Select(SkyrimSample.Tunic).ConfigureAwait(true);
            var records = stage.Records;
            stage.Marks.Crop([
                records.GetVisualDescendants().OfType<SearchComboBox>().First(),
                records.FindControl<DropDownButton>("ViewOptions")!,
                stage.Shown<FilterChipsView>(_ => true),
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
            await AddKidLayer(stage).ConfigureAwait(true);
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
        new("meshes-side-by-side", SkyrimSample.Create, [], async stage =>
        {
            // the made-up outfits have no male meshes
            await stage.Search("iron armor").ConfigureAwait(true);
            await stage.Select("Iron Armor").ConfigureAwait(true);
            await stage.SideBySide().ConfigureAwait(true);
        }),
        new("model-textures", SkyrimSample.Create, [], async stage =>
        {
            await Hunter(stage).ConfigureAwait(true);
            stage.ShowPanel("Model");
            await Stage.Until(() => stage.Project.Model is { Working: false, Meshes.Count: > 0 } model && model.Meshes.SelectMany(m => m.Shapes).SelectMany(s => s.Textures).All(t => t.Image is not null || t.Error is not null), "the textures").ConfigureAwait(true);
            await stage.Steady<ModelView>(_ => true, "the meshes").ConfigureAwait(true);
            var view = stage.Shown<ModelView>(_ => true);
            // the panel is mostly empty below the textures
            stage.Marks.Crop(view.GetVisualDescendants().OfType<Control>().Where(c => c is TextBlock or Image or Button && c.IsEffectivelyVisible && c.Bounds is { Width: > 0, Height: > 0 }));
        }),
        new("import-menu", SkyrimSample.Create, [], async stage =>
        {
            await Hunter(stage).ConfigureAwait(true);
            // the rule file entries are listed once the patchers are asked
            await Stage.Until(() => stage.Main.ImportSources.Count > 1, "the import entries").ConfigureAwait(true);
            await stage.OpenMenu(Strings.MenuFile, Strings.MenuImport).ConfigureAwait(true);
            await stage.Steady<MenuItem>(i => Equals(i.Header, Strings.ImportPlugin), "the import menu").ConfigureAwait(true);
            stage.Marks.Crop(stage.Window.GetVisualDescendants().OfType<MenuItem>().Where(i => i.IsEffectivelyVisible));
        }),
        new("export-preview", SkyrimSample.Create, [], async stage =>
        {
            await Boots(stage).ConfigureAwait(true);
            await stage.Choose("Armor material", "Leather").ConfigureAwait(true);
            await AddKidLayer(stage).ConfigureAwait(true);
            var export = await stage.ShowExport("/home/you/Documents/PatchStudio/My Patch", "My Patch").ConfigureAwait(true);
            export.ShowPreview = true;
            await Stage.Until(() => export is { Working: false, HasOutput: true }, "the preview").ConfigureAwait(true);
            export.SelectedOutput = export.Output.Single(f => f.Path.EndsWith("_KID.ini", StringComparison.Ordinal));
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
            await stage.ScrollTo("Tag").ConfigureAwait(true);
            await stage.ScrollTo("FallUI Item Sorter (FIS)").ConfigureAwait(true);
        }),
        new("apply-traits-mixed", SkyrimSample.Create, [], async stage =>
        {
            await stage.Search("hunter").ConfigureAwait(true);
            await stage.SelectAll(SkyrimSample.Boots, SkyrimSample.Hood).ConfigureAwait(true);
            var material = await stage.DropDown("Armor material").ConfigureAwait(true);
            await stage.ScrollPastSuggestions("Vanilla").ConfigureAwait(true);
            stage.Marks.Outline(material);
            CropEditor(stage, material);
        }),
        new("apply-traits-suggestion", SkyrimSample.Create, [], async stage =>
        {
            await Boots(stage).ConfigureAwait(true);
            await Stage.Until(() => stage.Project.Traits is { Working: false, Suggested.Count: > 0 }, "the suggestions").ConfigureAwait(true);
            var slot = await stage.DropDown("Slot").ConfigureAwait(true);
            await stage.ScrollPastSuggestions("Vanilla").ConfigureAwait(true);
            var suggested = Formats.Format(Formats.SuggestedTrait, "Armor Boots");
            stage.Marks.Outline(stage.Shown<TextBlock>(t => t.Text == suggested).FindAncestorOfType<StackPanel>()!);
            CropEditor(stage, slot);
        }),
        new("tool-layers", SkyrimSample.WithBodySlide, [], async stage =>
        {
            stage.InstallTools();
            await stage.AddToolLayers().ConfigureAwait(true);
            stage.ShowPanel("Layers");
            await stage.Steady<TextBlock>(t => t.Text == Strings.LayerNotBuilt, "the layers' states").ConfigureAwait(true);
            var view = stage.Shown<LayersView>(_ => true);
            stage.Marks.Crop([
                .. view.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible),
                stage.Shown<TextBlock>(t => t.Text == Strings.LayersLoadOrder),
            ]);
        }),
        new("dyndolod-settings", SkyrimSample.Create, [], async stage =>
        {
            stage.InstallTools();
            stage.Project.Layers.AddDynDolod.Execute().Subscribe();
            await stage.Dialog<LodWindow>().ConfigureAwait(true);
        }),
        new("pgpatcher-settings", SkyrimSample.Create, [], async stage =>
        {
            stage.Project.Layers.AddPgPatcher.Execute().Subscribe();
            await stage.Dialog<PgPatcherWindow>().ConfigureAwait(true);
        }),
        new("bodyslide-batch", SkyrimSample.WithBodySlide, [], async stage =>
        {
            stage.InstallTools();
            stage.Project.Layers.AddBodySlide.Execute().Subscribe();
            await stage.ChooseOutfits().ConfigureAwait(true);
            await stage.Steady<DataGridRow>(r => r.DataContext is OutfitRow { Name: SkyrimSample.Cuirass }, "the outfits").ConfigureAwait(true);
            // both panels are mostly empty below their rows
            stage.Marks.Crop(
                stage.Shown<DataGridRow>(r => r.DataContext is OutfitRow { Name: SkyrimSample.Cuirass }),
                stage.Shown<TextBox>(b => b.PlaceholderText == Strings.BodySlideSearch),
                stage.Shown<CheckBox>(c => c.Name == "Morphs"));
        }),
        new("synthesis-picker", SkyrimSample.Create, [], stage => stage.ShowSynthesisPicker(
        [
            // as Synthesis's list has them
            Listed("Synthesis-Collective", "ConjureNextToCaster", "Conjure Next To Caster", "Creates alternate versions of summoning spells that conjure next to the caster."),
            Listed("Synthesis-Collective", "EncounterZoneNames", "EncounterZoneNames", "Adds encounter zone levels to cell names and map markers, so you know what you're walking into!"),
            Listed("Synthesis-Collective", "Food-Remover-Plus", "Food-Remover-Plus", "Removes Food Items from Creation Engine Games like Skyrim and Enderal"),
        ])),
        new("voice-lines", FalloutSample.Create, [], stage => stage.ShowVoiceLines()),
    ];

    private static RegistryPatcher Listed(string user, string repository, string name, string description) =>
        new($"https://github.com/{user}/{repository}.git", $"{name}.csproj", name, description, ["Skyrim"], "");

    // the Editor panel holding this control
    private static void CropEditor(Stage stage, Visual control) => stage.Marks.Crop(control.FindAncestorOfType<TraitsDocumentView>()!);

    // a second layer, with one change of its own
    private static async Task AddKidLayer(Stage stage)
    {
        var layers = stage.Project.Layers;
        layers.Add.Execute(layers.Targets.Single(t => t.Name.Contains("(KID)", StringComparison.Ordinal))).Subscribe();
        await Stage.Until(() => stage.Project is { Busy.Working: false, Traits.Working: false }, "the KID layer").ConfigureAwait(true);
        await stage.Select(SkyrimSample.Tunic).ConfigureAwait(true);
        await stage.Choose("Armor material", "Leather").ConfigureAwait(true);
    }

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
