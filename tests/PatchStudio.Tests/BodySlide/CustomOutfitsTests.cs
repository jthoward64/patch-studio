// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Aura3D.Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.BodySlide;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.BodySlide;
using PatchStudio.Views.Models;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.BodySlide;

/// <summary>The main window while a custom BodySlide layer is active: outfits with a preset, sliders and zaps of their own, drawn as they are set.</summary>
public sealed class CustomOutfitsTests
{
    private static readonly OutfitId Boots = new("boots.osp", "Boots");
    private static readonly OutfitId Dress = new("later.osp", "Dress");

    [Fact]
    public Task SlidersStartFromThePresetMoveTogetherInOneStepAndAreTakenBack() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.WithSliders();
        using var project = ProjectSetup.Open(game.Write());
        var (list, settings) = await Added(project).ConfigureAwait(true);
        settings.HasOutfit.ShouldBeFalse();
        list.Selected = list.Rows.Single(r => r.Outfit.Id == Boots);
        (settings.IsMissing, settings.IsInLayer).ShouldBe((true, false));
        await settings.Add.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => settings.CanChange && settings.Sliders.Count == 2, "the outfit in the layer").ConfigureAwait(true);
        SliderRow Waist() => settings.Sliders.Single(s => s.Name == "Waist");

        // the outfit's own values, then the preset's where it has them
        (Waist().Small, Waist().Big).ShouldBe((10, 20));
        settings.Preset = settings.Presets.Single(p => p.Label == "Slim");
        await Ui.Until(() => Waist().Big == 40, "the preset").ConfigureAwait(true);
        (Waist().Small, Waist().IsSet).ShouldBe((10, false));

        Waist().BigTrack = 50.3;
        Waist().BigTrack = 61.2;
        Waist().Small = -15;
        (Waist().Big, Waist().Small, Waist().SmallTrack, Waist().IsSet).ShouldBe((61, -15, 0, true));
        Of(project, Boots).Sliders.ShouldBeEmpty();
        await Ui.Until(() => Of(project, Boots).Sliders.Count == 1, "the drag at rest").ConfigureAwait(true);
        Of(project, Boots).Sliders["Waist"].ShouldBe(new SliderValue(-15, 61));
        // what the track shows of a value past its end is not a move
        Waist().SmallTrack = 0;
        Waist().Small.ShouldBe(-15);

        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        (Waist().Small, Waist().Big, Waist().IsSet).ShouldBe((10, 40, false));
        await project.Redo.Execute().ToTask().ConfigureAwait(true);
        settings.OnlySet = true;
        settings.Sliders.Select(s => s.Name).ShouldBe(["Waist"]);
        Waist().Reset();
        await Ui.Until(() => settings.Sliders.Count == 0, "the slider taken back").ConfigureAwait(true);
        (settings.OnlySet, settings.Search) = (false, "HIP");
        settings.Sliders.Select(s => s.Name).ShouldBe(["Hips"]);
    });

    [Fact]
    public Task ZapsAndThePresetGoToEverySelectedOutfitOfTheLayer() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.WithSliders();
        using var project = ProjectSetup.Open(game.Write());
        var (list, settings) = await Added(project).ConfigureAwait(true);
        var (boots, dress, other) = (list.Rows.Single(r => r.Outfit.Id == Boots), list.Rows.Single(r => r.Outfit.Id == Dress), list.Rows.Single(r => r.File == "earlier.osp"));
        (list.Selected, list.SelectedRows) = (boots, [boots, dress]);
        (list.IsCustom, list.CanChange(null, held: false), list.CanChange(null, held: true)).ShouldBe((true, true, false));
        await list.Add.Execute(null).ToTask().ConfigureAwait(true);
        await Ui.Until(() => settings.CanChange, "both in the layer").ConfigureAwait(true);
        list.Rows.Count(r => r.InLayer).ShouldBe(2);

        list.SelectedRows = [boots, dress, other];
        settings.Several.ShouldBe(Formats.Format(Formats.OutfitSettingsSeveral, 2));
        settings.CanAdd.ShouldBeTrue();
        settings.Preset = settings.Presets.Single(p => p.Label == "Slim");
        settings.Zaps.Single().IsOn.ShouldBeFalse();
        settings.Zaps.Single().IsOn = true;
        await Ui.Until(() => settings.Zaps.Single().IsSet, "the zap").ConfigureAwait(true);
        foreach (var outfit in new[] { Boots, Dress })
        {
            (Of(project, outfit).Preset!.Name, Of(project, outfit).Zaps["Laces"]).ShouldBe(("Slim", true));
        }
        Custom(project).Count.ShouldBe(2);

        // two that write one file cannot both be built
        await list.Add.Execute(other).ToTask().ConfigureAwait(true);
        var editor = (LayerOutfitsViewModel)project.Workspaces!.Current.Editor;
        await Ui.Until(() => other.IsTied && editor.Problems.Count > 0, "the conflict told").ConfigureAwait(true);
        list.SelectedRows = [boots, dress];
        await list.Remove.Execute(other).ToTask().ConfigureAwait(true);
        await Ui.Until(() => editor.Problems.Count == 0, "the conflict gone").ConfigureAwait(true);
        await settings.ResetAll.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !settings.Zaps.Single().IsSet, "the zaps taken back").ConfigureAwait(true);
        Of(project, Dress).ShouldBe(new OutfitSettings { Preset = Of(project, Boots).Preset });
    });

    [Fact]
    public Task AnOutfitOfABatchLayerIsCustomizedInALayerAboveWithThePresetItHas() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.WithSliders();
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        await project.Layers.AddBodySlide.Execute().ToTask().ConfigureAwait(true);
        var batch = project.Session!.ActiveLayer!;
        var editor = (LayerOutfitsViewModel)project.Workspaces!.Current.Editor;
        var list = (OutfitListViewModel)project.Workspaces.Current.List;
        await Ui.Until(() => editor.CanChange, "the outfits read").ConfigureAwait(true);
        editor.Groups.Single(g => g.Name == "All").IsChosen = true;
        editor.Preset = editor.Presets.Single(p => p.Label == "Slim");
        await Ui.Until(() => list.Rows.Any(r => r.InLayer) && editor.Preset is not null, "the batch layer").ConfigureAwait(true);
        var boots = list.Rows.Single(r => r.Outfit.Id == Boots);
        (list.Selected, list.SelectedRows) = (boots, [boots]);

        await list.Customize.Execute(null).ToTask().ConfigureAwait(true);

        await Ui.Until(() => list.IsCustom && editor.Settings.CanChange, "the custom layer").ConfigureAwait(true);
        var custom = project.Session!.ActiveLayer!;
        list.Selected!.Outfit.Id.ShouldBe(Boots);
        Custom(project).ShouldHaveSingleItem().Value.Preset!.Name.ShouldBe("Slim");

        // the next goes into the same layer
        await project.ActivateAsync(batch).ConfigureAwait(true);
        await list.Customize.Execute(list.Rows.Single(r => r.Outfit.Id == Dress)).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.ActiveLayer == custom && Custom(project).Count == 2, "the second outfit").ConfigureAwait(true);
    });

    [Fact]
    public Task TheOutfitStaysInA3DViewOfOneSizeWhileASliderIsDragged() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.WithSliders();
        using var project = ProjectSetup.Open(game.Write());
        project.BodySlideCache = game.Tree.Path("cache");
        var (list, settings) = await Added(project).ConfigureAwait(true);
        var boots = list.Rows.Single(r => r.Outfit.Id == Boots);
        await list.Add.Execute(boots).ToTask().ConfigureAwait(true);
        list.Selected = boots;
        var mesh = project.Mesh3D!;
        mesh.IsShown = true;
        var window = new Window { Width = 500, Height = 700, Content = new Mesh3DView { DataContext = mesh } };
        window.Show();
        await Ui.Until(() => settings.Sliders.Count == 2 && settings.CanChange && mesh.Parts.Count > 0 && !mesh.Working, "the outfit drawn", () => $"{mesh.Message}").ConfigureAwait(true);
        var scene = window.GetVisualDescendants().OfType<Aura3DView>().Single();
        await Ui.Until(() => scene.Bounds.Height > 0, "the view laid out").ConfigureAwait(true);
        List<int> drawn = [];
        List<double> heights = [];
        mesh.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(mesh.Parts))
            {
                drawn.Add(mesh.Parts.Count);
            }
        };
        scene.SizeChanged += (_, e) => heights.Add(e.NewSize.Height);

        var waist = settings.Sliders.Single(s => s.Name == "Waist");
        for (var value = 30; value < 60; value++)
        {
            waist.BigTrack = value;
            await Task.Delay(10, TestContext.Current.CancellationToken).ConfigureAwait(true);
        }

        await Ui.Until(() => drawn.Count > 2 && !mesh.Working, "the drag drawn", () => $"{drawn.Count}").ConfigureAwait(true);
        drawn.ShouldAllBe(parts => parts == mesh.Parts.Count);
        heights.ShouldBeEmpty();
        window.Close();
    });

    [Fact]
    public Task TheMeshIsDrawnAsTheSlidersStandBeforeTheProjectHasThem() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.WithSliders();
        using var project = ProjectSetup.Open(game.Write());
        project.BodySlideCache = game.Tree.Path("cache");
        var (list, settings) = await Added(project).ConfigureAwait(true);
        await list.Add.Execute(list.Rows.Single(r => r.Outfit.Id == Boots)).ToTask().ConfigureAwait(true);
        list.Selected = list.Rows.Single(r => r.Outfit.Id == Boots);
        await Ui.Until(() => settings.Sliders.Count == 2 && settings.CanChange, "the sliders").ConfigureAwait(true);
        var mesh = project.Mesh3D!;
        mesh.IsShown = true;
        float Height() => mesh.Parts.Count == 0 ? float.NaN : mesh.Parts.Single(p => p.Part.Name == "StormcloakFSLEEVES:0").Part.Positions.Span[2];
        await Ui.Until(() => mesh.Parts.Count > 0, "the outfit drawn", () => $"{mesh.Message}").ConfigureAwait(true);
        (mesh.HasChoice, mesh.HasWeights, mesh.Weight).ShouldBe((false, true, 100));
        var before = Height();

        settings.Sliders.Single(s => s.Name == "Waist").BigTrack = 70;

        await Ui.Until(() => Math.Abs(Height() - before - 5) < 0.01, "the slider drawn", () => $"{Height() - before} {mesh.Message}").ConfigureAwait(true);
        mesh.KeepsView.ShouldBeTrue();
        await Ui.Until(() => Custom(project)[Boots].Sliders.Count == 1, "the drag at rest").ConfigureAwait(true);
        mesh.Weight = 0;
        (Height() - before).ShouldBe(-1, 0.01);
        mesh.Weight = 50;
        (Height() - before).ShouldBe(2, 0.01);

        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        mesh.Weight = 100;
        await Ui.Until(() => Math.Abs(Height() - before) < 0.01, "the undone slider", () => $"{Height() - before}").ConfigureAwait(true);
    });

    [Fact]
    public Task EitherEndOfEverySliderIsCopiedToTheOtherInOneStep() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.WithSliders();
        using var project = ProjectSetup.Open(game.Write());
        var (list, settings) = await Added(project).ConfigureAwait(true);
        var boots = list.Rows.Single(r => r.Outfit.Id == Boots);
        await list.Add.Execute(boots).ToTask().ConfigureAwait(true);
        (list.Selected, list.SelectedRows) = (boots, [boots]);
        await Ui.Until(() => settings.CanChange && settings.Sliders.Count == 2, "the sliders").ConfigureAwait(true);
        var waist = settings.Sliders.Single(s => s.Name == "Waist");
        settings.Search = "hips";

        waist.Small = 35;
        await settings.CopyToHigh.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => waist.Big == 35, "low copied to high").ConfigureAwait(true);
        // the move not sent yet is a step of its own, and a slider alike at both ends stays the preset's
        Of(project, Boots).Sliders.ShouldBe(new Dictionary<string, SliderValue> { ["Waist"] = new(35, 35) });
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => (waist.Small, waist.Big) == (35, 20), "the copy undone").ConfigureAwait(true);

        await settings.CopyToLow.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => (waist.Small, waist.Big) == (20, 20), "high copied to low").ConfigureAwait(true);
    });

    [Fact]
    public Task AnOutfitOfOneMeshHasOneValueForEachSliderAndNoWeightToChoose() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        using var game = BodySlideGame.WithSliders(weights: false);
        using var project = ProjectSetup.Open(game.Write());
        project.BodySlideCache = game.Tree.Path("cache");
        var (list, settings) = await Added(project).ConfigureAwait(true);
        var boots = list.Rows.Single(r => r.Outfit.Id == Boots);
        await list.Add.Execute(boots).ToTask().ConfigureAwait(true);
        var window = new Window { Width = 1600, Height = 900, Content = new ProjectView { DataContext = project } };
        window.Show();
        (list.Selected, list.SelectedRows) = (boots, [boots]);
        IEnumerable<Slider> Tracks() => window.GetVisualDescendants().OfType<OutfitSettingsView>().SingleOrDefault()?.FindControl<ListBox>("Sliders")?.GetVisualDescendants().OfType<Slider>().Where(s => s.IsEffectivelyVisible) ?? [];
        await Ui.Until(() => Tracks().Count() == 2, "a track for each slider", () => $"{Tracks().Count()}").ConfigureAwait(true);
        settings.HasWeights.ShouldBeFalse();
        Tracks().ShouldAllBe(t => Grid.GetColumn(t) == 1 && Grid.GetColumnSpan(t) == 3);
        window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "CopyToHigh").IsEffectivelyVisible.ShouldBeFalse();

        var mesh = project.Mesh3D!;
        mesh.IsShown = true;
        await Ui.Until(() => mesh.Parts.Count > 0, "the outfit drawn", () => $"{mesh.Message}").ConfigureAwait(true);
        mesh.HasWeights.ShouldBeFalse();
        float Height() => mesh.Parts.Single(p => p.Part.Name == "StormcloakFSLEEVES:0").Part.Positions.Span[2];
        var before = Height();
        Tracks().Single(t => t.DataContext is SliderRow { Name: "Waist" }).Value = 70;
        await Ui.Until(() => Math.Abs(Height() - before - 5) < 0.01, "the slider drawn", () => $"{Height() - before} {mesh.Message}").ConfigureAwait(true);
        errors.Logged.Where(e => !e.Contains("DockCapability", StringComparison.Ordinal)).Distinct().ShouldBeEmpty();
        window.Close();
    });

    [Fact]
    public Task TheViewMovesSlidersAndSetsZaps() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        using var game = BodySlideGame.WithSliders();
        using var project = ProjectSetup.Open(game.Write());
        var (list, settings) = await Added(project).ConfigureAwait(true);
        var window = new Window { Width = 1600, Height = 900, Content = new ProjectView { DataContext = project } };
        window.Show();
        OutfitSettingsView? View() => window.GetVisualDescendants().OfType<OutfitSettingsView>().SingleOrDefault();
        await Ui.Until(() => View()?.FindControl<TextBlock>("Hint")?.IsEffectivelyVisible == true, "the hint").ConfigureAwait(true);
        list.Selected = list.Rows.Single(r => r.Outfit.Id == Boots);
        await Ui.Until(() => View()!.FindControl<Button>("AddOutfits")!.IsEffectivelyVisible, "the outfit offered").ConfigureAwait(true);
        await settings.Add.Execute().ToTask().ConfigureAwait(true);
        IEnumerable<Slider> Tracks() => View()!.FindControl<ListBox>("Sliders")!.GetVisualDescendants().OfType<Slider>();
        await Ui.Until(() => Tracks().Count() == 4, "the sliders").ConfigureAwait(true);
        Custom(project)[Boots].ShouldBe(new OutfitSettings());

        Tracks().Single(t => t is { DataContext: SliderRow { Name: "Waist" } } && Grid.GetColumn(t) == 3).Value = 80;
        await Ui.Until(() => Custom(project)[Boots].Sliders.Count == 1, "the slider moved").ConfigureAwait(true);
        Custom(project)[Boots].Sliders["Waist"].ShouldBe(new SliderValue(null, 80));

        View()!.FindControl<TabControl>("SettingTabs")!.SelectedIndex = 1;
        await Ui.Until(() => View()!.FindControl<ListBox>("Zaps")?.GetVisualDescendants().OfType<CheckBox>().Any() == true, "the zaps").ConfigureAwait(true);
        View()!.FindControl<ListBox>("Zaps")!.GetVisualDescendants().OfType<CheckBox>().Single().IsChecked = true;
        await Ui.Until(() => Custom(project)[Boots].Zaps.Count == 1, "the zap set").ConfigureAwait(true);
        errors.Logged.Where(e => !e.Contains("DockCapability", StringComparison.Ordinal)).Distinct().ShouldBeEmpty();
        window.Close();
    });

    [Fact]
    public Task ATogglesCheckBoxHoldsTheSlidersAndZapsItSetsUntilItIsClearedAgain() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        using var game = BodySlideGame.WithBase();
        using var project = ProjectSetup.Open(game.Write());
        var (list, settings) = await Added(project).ConfigureAwait(true);
        var boots = list.Rows.Single(r => r.Outfit.Id == Boots);
        await list.Add.Execute(boots).ToTask().ConfigureAwait(true);
        var window = new Window { Width = 1600, Height = 900, Content = new ProjectView { DataContext = project } };
        window.Show();
        (list.Selected, list.SelectedRows) = (boots, [boots]);
        IEnumerable<T> Shown<T>(string name, string box = "Sliders")
            where T : Control =>
            window.GetVisualDescendants().OfType<OutfitSettingsView>().SingleOrDefault()?.FindControl<ListBox>(box)?.GetVisualDescendants().OfType<T>()
                .Where(c => c.IsEffectivelyVisible && c.DataContext is SliderRow { Name: var slider } && slider == name) ?? [];
        await Ui.Until(() => settings.CanChange && Shown<CheckBox>("Corset").Any(), "the toggle", () => $"{settings.ReadProblem} {settings.Sliders.Count}").ConfigureAwait(true);
        settings.Sliders.Select(s => s.Name).ShouldBe(["Waist", "Hips", "Calf", "Corset"], ignoreOrder: true);
        settings.Zaps.Select(z => z.Name).ShouldBe(["Laces", "Cuff"], ignoreOrder: true);
        (settings.IsReading, settings.ReadProblem).ShouldBe((false, null));
        Shown<Slider>("Corset").ShouldBeEmpty();
        var (waist, laces) = (settings.Sliders.Single(s => s.Name == "Waist"), settings.Zaps.Single(z => z.Name == "Laces"));
        (waist.Small, waist.Big, waist.IsFree, laces.IsOn).ShouldBe((10, 20, true, false));

        Shown<CheckBox>("Corset").Single().IsChecked = true;

        await Ui.Until(() => !waist.IsFree, "the slider held").ConfigureAwait(true);
        Of(project, Boots).Sliders.ShouldBe(new Dictionary<string, SliderValue> { ["Corset"] = new(100, 100) });
        (waist.Small, waist.Big, waist.IsSet, laces.IsOn, laces.IsFree).ShouldBe((80, 80, false, true, false));
        var held = Formats.Format(Formats.OutfitSliderHeld, "Corset");
        laces.HeldBy.ShouldBe(held);
        await Ui.Until(() => Shown<TextBlock>("Waist").Any(t => t.Text == held), "what holds it").ConfigureAwait(true);
        Shown<Slider>("Waist").ShouldAllBe(s => !s.IsEffectivelyEnabled && s.Value == 80);
        Shown<Slider>("Hips").ShouldAllBe(s => s.IsEffectivelyEnabled);

        // the values under the toggle stay the user's
        await settings.CopyToHigh.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Of(project, Boots).Sliders.ContainsKey("Waist"), "low copied to high").ConfigureAwait(true);
        Of(project, Boots).Sliders["Waist"].ShouldBe(new SliderValue(null, 10));
        await project.Undo.Execute().ToTask().ConfigureAwait(true);

        settings.Sliders.OfType<ToggleRow>().Single().Reset();
        await Ui.Until(() => waist.IsFree, "the slider free").ConfigureAwait(true);
        (waist.Small, waist.Big, laces.IsOn).ShouldBe((10, 20, false));
        Of(project, Boots).ShouldBe(new OutfitSettings());

        settings.Zaps.Single(z => z.Name == "Cuff").IsOn = true;
        await Ui.Until(() => Of(project, Boots).Zaps.ContainsKey("Cuff"), "the base project's zap").ConfigureAwait(true);
        var rows = (await project.Workspaces!.Current.Focused!.PreviewAsync().ConfigureAwait(true)).Shown.Single().Rows;
        rows.Single(r => r.Label == Strings.BodySlideZaps).Value.ShouldContain("Cuff");
        errors.Logged.Where(e => !e.Contains("DockCapability", StringComparison.Ordinal)).Distinct().ShouldBeEmpty();
        window.Close();
    });

    [Fact]
    public Task AMissingBaseProjectIsToldWithTheLayersProblems() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.WithBase(installed: false);
        using var project = ProjectSetup.Open(game.Write());
        var (list, settings) = await Added(project).ConfigureAwait(true);
        var editor = (LayerOutfitsViewModel)project.Workspaces!.Current.Editor;
        var boots = list.Rows.Single(r => r.Outfit.Id == Boots);
        editor.Problems.ShouldBeEmpty();

        await list.Add.Execute(boots).ToTask().ConfigureAwait(true);
        (list.Selected, list.SelectedRows) = (boots, [boots]);

        await Ui.Until(() => settings.Sliders.Count == 2 && editor.Problems.Count > 0, "the outfit in the layer").ConfigureAwait(true);
        editor.Problems.ShouldBe([Formats.Format(Formats.BodySlideBaseGone, "Boots", "Legs")]);
        editor.Summary.ShouldBe(Formats.Format(Formats.BodySlideSummary, 1));
    });

    private static IReadOnlyDictionary<OutfitId, OutfitSettings> Custom(ProjectViewModel project) => ((OutfitChoices)project.Session!.Project.Layers.Single(l => l.Settings is OutfitChoices { Custom: not null }).Settings!).Custom!;

    private static OutfitSettings Of(ProjectViewModel project, OutfitId outfit) => Custom(project)[outfit];

    // a new custom layer, the outfits read
    private static async Task<(OutfitListViewModel List, OutfitSettingsViewModel Settings)> Added(ProjectViewModel project)
    {
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        await project.Layers.AddCustomOutfits.Execute().ToTask().ConfigureAwait(true);
        var editor = project.Workspaces!.Current.Editor.ShouldBeOfType<LayerOutfitsViewModel>();
        await Ui.Until(() => editor.CanChange, "the outfits read").ConfigureAwait(true);
        return ((OutfitListViewModel)project.Workspaces.Current.List, editor.Settings);
    }
}
