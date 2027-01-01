// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.DynDolod;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Tools;
using PatchStudio.Views.DynDolod;
using Shouldly;

namespace PatchStudio.Tests.Tools;

/// <summary>Building layers from the Edit menu, a layer's row and the windows that add them, with scripts in the place of xLODGen and FasterNGIO.</summary>
public sealed class LayerBuildersTests
{
    [Fact]
    public Task BuildAllBuildsAToolLayerThatWasAddedButNeverRun() => Headless.Run(async () =>
    {
        using var lab = await Lab.OpenAsync().ConfigureAwait(true);
        await lab.Project.Layers.AddGrass.Execute().ToTask().ConfigureAwait(true);
        await lab.Tagged(lab.Grass, Strings.LayerNotBuilt).ConfigureAwait(true);

        await lab.Project.BuildAll.Execute().ToTask().ConfigureAwait(true);

        await lab.Tagged(lab.Grass, null).ConfigureAwait(true);
        File.Exists(lab.Game.Tree.Path("MO2/mods/Test/Grass/Tamrielx0000y0000.cgid")).ShouldBeTrue();
        lab.Asked.ShouldBeEmpty();
    });

    [Fact]
    public Task BuildAllHoldsTheWindowFromItsFirstStepToItsLast() => Headless.Run(async () =>
    {
        using var lab = await Lab.OpenAsync().ConfigureAwait(true);
        await lab.Project.Layers.AddTerrain.Execute().ToTask().ConfigureAwait(true);
        await lab.Project.Layers.AddGrass.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !lab.Project.Busy!.Working, "the project idle").ConfigureAwait(true);
        var busy = lab.Project.Busy!;
        List<bool> held = [];
        using var watching = busy.WhenAnyValue(b => b.Working, b => b.Shown, (w, s) => w && s is not null).Subscribe(held.Add);

        await lab.Project.BuildAll.Execute().ToTask().ConfigureAwait(true);

        // from the first card to the run's end, which may come after the command
        List<bool> run = [.. held.SkipWhile(h => !h)];
        run.ShouldNotBeEmpty();
        run.SkipLast(run[^1] ? 0 : 1).ShouldAllBe(h => h);
        await lab.Tagged(lab.Terrain, null).ConfigureAwait(true);
        await lab.Tagged(lab.Grass, null).ConfigureAwait(true);
    });

    [Fact]
    public Task CancelInAStepOfBuildAllStopsTheWholeRun() => Headless.Run(async () =>
    {
        using var lab = await Lab.OpenAsync().ConfigureAwait(true);
        await lab.Project.Layers.AddGrass.Execute().ToTask().ConfigureAwait(true);
        await lab.Project.Layers.AddTerrain.Execute().ToTask().ConfigureAwait(true);

        var building = lab.Project.BuildAll.Execute().ToTask();
        await Ui.Until(() => lab.Project.Busy!.Shown is { } shown && shown.Text != Strings.BuildingLayers, "the grass step").ConfigureAwait(true);
        lab.Project.Busy!.Shown!.Cancel!.Execute(null);
        await building.ConfigureAwait(true);

        await lab.Tagged(lab.Grass, Strings.LayerNotBuilt).ConfigureAwait(true);
        await lab.Tagged(lab.Terrain, Strings.LayerNotBuilt).ConfigureAwait(true);
        Directory.Exists(lab.Game.Tree.Path("MO2/mods/Test/meshes/terrain")).ShouldBeFalse();
    });

    [Fact]
    public Task ClosingTheProjectInAStepOfBuildAllStopsTheRunQuietly() => Headless.Run(async () =>
    {
        using var lab = await Lab.OpenAsync().ConfigureAwait(true);
        await lab.Project.Layers.AddGrass.Execute().ToTask().ConfigureAwait(true);
        await lab.Project.Layers.AddTerrain.Execute().ToTask().ConfigureAwait(true);

        var building = lab.Project.BuildAll.Execute().ToTask();
        await Ui.Until(() => lab.Project.Busy!.Shown is { } shown && shown.Text != Strings.BuildingLayers, "the grass step").ConfigureAwait(true);
        lab.Project.IsWorking.ShouldBeTrue();
        lab.Project.Dispose();
        await building.ConfigureAwait(true);

        lab.Project.IsWorking.ShouldBeFalse();
        Directory.Exists(lab.Game.Tree.Path("MO2/mods/Test/meshes/terrain")).ShouldBeFalse();
        File.Exists(lab.Game.Tree.Path("MO2/mods/Test/Grass/Tamrielx0000y0000.cgid")).ShouldBeFalse();
    });

    [Fact]
    public Task BuildAllShowsWhatEveryStepLeftInOneWindowOnceTheLastIsBuilt() => Headless.Run(async () =>
    {
        using var lab = await Lab.OpenAsync().ConfigureAwait(true);
        await lab.Project.Layers.AddTerrain.Execute().ToTask().ConfigureAwait(true);
        await lab.Project.Layers.AddGrass.Execute().ToTask().ConfigureAwait(true);
        var layers = lab.Project.Session!.Project.Layers;
        string[] names = [layers.Single(l => l.Settings is TerrainSettings).Name, layers.Single(l => l.Settings is GrassSettings).Name];
        List<(NoticeList Notice, bool Built)> told = [];
        using var telling = lab.Project.ShowNotice.RegisterHandler(context =>
        {
            told.Add((context.Input, File.Exists(lab.Game.Tree.Path("MO2/mods/Test/meshes/terrain/Tamriel/Tamriel.4.0.0.btr"))
                && File.Exists(lab.Game.Tree.Path("MO2/mods/Test/Grass/Tamrielx0000y0000.cgid"))));
            context.SetOutput(System.Reactive.Unit.Default);
        });

        await lab.Project.BuildAll.Execute().ToTask().ConfigureAwait(true);

        var (notice, built) = told.ShouldHaveSingleItem();
        built.ShouldBeTrue();
        (notice.Title, notice.Intro, notice.Rows.Count).ShouldBe((Strings.BuildNoticesTitle, Strings.BuildNoticesIntro, 0));
        notice.Sections.ShouldNotBeNull().Select(s => (s.Heading, string.Join('|', s.Notices.Select(n => n.Title))))
            .ShouldBe([(names[0], Strings.LodNoticeTitle), (names[1], Strings.GrassNoticeTitle)]);
        notice.Sections[1].Notices[0].Rows.Select(r => r.Text).ShouldContain("odd grass");
    });

    [Fact]
    public Task AddAndBuildBuildsTheNewLayerAsItIsAdded() => Headless.Run(async () =>
    {
        using var lab = await Lab.OpenAsync(build: true).ConfigureAwait(true);

        await lab.Project.Layers.AddGrass.Execute().ToTask().ConfigureAwait(true);

        await lab.Tagged(lab.Grass, null).ConfigureAwait(true);
        lab.WasAdding.ShouldBe([true]);
        File.Exists(lab.Game.Tree.Path("MO2/mods/Test/Grass/Tamrielx0000y0000.cgid")).ShouldBeTrue();
    });

    [Fact]
    public Task ALayerBelowThatNeedsBuildingIsOfferedFirstAndBuiltOnlyWhenAskedTo() => Headless.Run(async () =>
    {
        using var lab = await Lab.OpenAsync().ConfigureAwait(true);
        await lab.Project.Layers.AddTerrain.Execute().ToTask().ConfigureAwait(true);
        await lab.Project.Layers.AddGrass.Execute().ToTask().ConfigureAwait(true);
        await lab.Tagged(lab.Terrain, Strings.LayerNotBuilt).ConfigureAwait(true);
        await lab.Tagged(lab.Grass, Strings.LayerNotBuilt).ConfigureAwait(true);
        string[] below = [Formats.Format(Formats.BuildBelowLine, "xLODGen", Strings.LayerNotBuilt)];

        lab.Answer = null;
        await lab.Project.Layers.Build.Execute(lab.Grass()!).ToTask().ConfigureAwait(true);
        lab.Asked.ShouldBe([below]);
        lab.Grass()!.BuildTag.ShouldBe(Strings.LayerNotBuilt);
        lab.Terrain()!.BuildTag.ShouldBe(Strings.LayerNotBuilt);

        lab.Answer = false;
        await lab.Project.Layers.Build.Execute(lab.Grass()!).ToTask().ConfigureAwait(true);
        await lab.Tagged(lab.Grass, null).ConfigureAwait(true);
        lab.Asked.Count.ShouldBe(2);
        lab.Terrain()!.BuildTag.ShouldBe(Strings.LayerNotBuilt);

        lab.Answer = true;
        await lab.Project.Layers.Build.Execute(lab.Grass()!).ToTask().ConfigureAwait(true);
        await lab.Tagged(lab.Terrain, null).ConfigureAwait(true);
        await lab.Tagged(lab.Grass, null).ConfigureAwait(true);
        lab.Asked.Count.ShouldBe(3);
        lab.Project.Problems.ShouldBeEmpty();

        await lab.Project.Layers.Build.Execute(lab.Grass()!).ToTask().ConfigureAwait(true);
        lab.Asked.Count.ShouldBe(3);
    });

    [Fact]
    public Task TheAddWindowOffersAddAndBuildWhileAChangeOnlySaves() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        var worlds = new GrassWorlds(["One"], [], []);
        Button Named(Window window, string name) => window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == name);

        var adding = new GrassViewModel(worlds, GrassSettings.Default) { Saving = new SaveChoice(adding: true) };
        var window = new GrassWindow(adding);
        var owner = new Window();
        owner.Show();
        var closed = window.ShowDialog<bool>(owner);
        await Ui.Until(() => window.GetVisualDescendants().OfType<Button>().Any(), "the buttons").ConfigureAwait(true);
        (Named(window, "AddAndBuild").IsVisible, Named(window, "AddAndBuild").IsDefault, Named(window, "AddOnly").IsVisible, Named(window, "Use").IsVisible).ShouldBe((true, true, true, false));
        Named(window, "AddAndBuild").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        (await closed.ConfigureAwait(true)).ShouldBeTrue();
        adding.Saving.Build.ShouldBeTrue();

        var changing = new GrassViewModel(worlds, GrassSettings.Default);
        window = new GrassWindow(changing);
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<Button>().Any(), "the buttons").ConfigureAwait(true);
        (Named(window, "AddAndBuild").IsVisible, Named(window, "AddOnly").IsVisible, Named(window, "Use").IsVisible, Named(window, "Use").IsDefault).ShouldBe((false, false, true, true));
        window.Close();
        owner.Close();
        errors.Logged.ShouldBeEmpty();
    });

    // a project of one world with grass and terrain, its LOD programs scripts
    private sealed class Lab : IDisposable
    {
        private readonly List<IDisposable> _held = [];

        public SkyrimMo2 Game { get; } = new();

        public ProjectViewModel Project { get; private set; } = null!;

        public List<IReadOnlyList<string>> Asked { get; } = [];

        public List<bool> WasAdding { get; } = [];

        public bool? Answer { get; set; }

        public static async Task<Lab> OpenAsync(bool build = false)
        {
            var lab = new Lab();
            try
            {
                await lab.SetUpAsync(build).ConfigureAwait(true);
                return lab;
            }
            catch
            {
                lab.Dispose();
                throw;
            }
        }

        private async Task SetUpAsync(bool build)
        {
            var game = Game;
            game.Master.Worldspaces.AddNew("Tamriel");
            game.Files("Land", "meshes/landscape/grass/grass.nif", "grass");
            game.Files("Land", "textures/landscape/dirt.dds", "dirt");
            game.Files("Land", "lodsettings/Tamriel.lod", "t");
            var ngio = FakeFasterNgio.Write(game.Tree);
            var xlodgen = FakeXLodGen.Write(game.Tree);
            var project = Project = ProjectSetup.Open(game.Write());
            var lab = this;
            await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
            string? grass = ngio, terrain = xlodgen;
            project.DynDolod = new([])
            {
                Grass = new(() => grass, p => grass = p),
                GrassCache = game.Tree.Path("cache"),
                Terrain = new(() => terrain, p => terrain = p),
                Cache = game.Tree.Path("cache"),
                Host = f => new ShellHost(f),
            };
            lab._held.Add(project.AskDynDolod.Grass.RegisterHandler(context =>
            {
                lab.WasAdding.Add(context.Input.Saving.Adding);
                context.Input.Saving.Build = build;
                context.SetOutput(true);
            }));
            lab._held.Add(project.AskDynDolod.Terrain.RegisterHandler(context => context.SetOutput(true)));
            lab._held.Add(project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(true)));
            lab._held.Add(project.ShowNotice.RegisterHandler(context => context.SetOutput(System.Reactive.Unit.Default)));
            lab._held.Add(project.AskBuildBelow.RegisterHandler(context =>
            {
                lab.Asked.Add(context.Input.Lines);
                context.SetOutput(lab.Answer);
            }));
        }

        public LayerRow? Grass() => Row(r => r.IsGrass);

        public LayerRow? Terrain() => Row(r => r.IsTerrain);

        public Task Tagged(Func<LayerRow?> row, string? tag) =>
            Ui.Until(() => row()?.Build is { } build && build.Tag == tag, $"the tag {tag}", () => $"{row()?.Build}; {string.Join("; ", Project.Problems)}");

        public void Dispose()
        {
            _held.ForEach(h => h.Dispose());
            Project?.Dispose();
            Game.Dispose();
        }

        private LayerRow? Row(Func<LayerRow, bool> which) => Project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(which);
    }
}
