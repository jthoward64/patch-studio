// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.DynDolod;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.DynDolod;
using Shouldly;

namespace PatchStudio.Tests.DynDolod;

/// <summary>xLODGen layers from the Layers panel, with a script in the place of the program.</summary>
public sealed class TerrainRunnerTests
{
    [Fact]
    public Task ALayerIsAddedGeneratedAndConfiguredInXLodGen() => Headless.Run(async () =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the program is a shell script");
        using var game = new SkyrimMo2();
        game.Files("Land", "textures/landscape/dirt.dds", "dirt");
        game.Files("Land", "lodsettings/Tamriel.lod", "t");
        game.Files("Land", "lodsettings/Other.lod", "o");
        var program = FakeXLodGen.Write(game.Tree);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        string? kept = null;
        project.DynDolod = new([]) { Terrain = new(() => kept, p => kept = p), Cache = game.Tree.Path("cache"), Host = f => new ShellHost(f) };
        using var setting = project.AskDynDolod.Terrain.RegisterHandler(context =>
        {
            context.Input.Worlds.IsCustom = true;
            context.Input.Worlds.Worlds.Single(w => w.Name == "Other").IsOn = false;
            context.SetOutput(true);
        });
        using var picking = project.AskProgram.RegisterHandler(context => context.SetOutput(program));
        using var making = project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(true));
        using var telling = project.ShowNotice.RegisterHandler(context => context.SetOutput(System.Reactive.Unit.Default));
        LayerRow? Found() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsTerrain);
        Task Tagged(string? tag) => Ui.Until(() => Found()?.Build is { } build && build.Tag == tag, $"the tag {tag}", () => $"{Found()?.Build}; {string.Join("; ", project.Problems.Select(p => p.Text))}");
        TerrainSettings Settings() => project.Session!.Project.Layers.Single(l => l.Terrain is not null).Terrain!;

        await project.Layers.AddTerrain.Execute().ToTask().ConfigureAwait(true);
        await Tagged(Strings.LayerNotBuilt).ConfigureAwait(true);
        (kept, Found()!.IsLod, Found()!.IsDynDolod, Found()!.Reruns).ShouldBe((program, true, false, false));
        Settings().ShouldBe(new TerrainSettings { Worlds = ["Tamriel"] });

        await project.Layers.GenerateLod.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);
        File.Exists(game.Tree.Path("MO2/mods/Test/meshes/terrain/Tamriel/Tamriel.4.0.0.btr")).ShouldBeTrue();

        game.Tree.File("saved.ini", "[SSE LOD Options]\nTerrainQualityLOD4=3\n");
        await project.Layers.SetUpLod.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);
        Settings().ShouldBe(new TerrainSettings { Options = new Dictionary<string, string> { ["TerrainQualityLOD4"] = "3" } });
        File.Exists(game.Tree.Path("MO2/mods/Test/meshes/terrain/Other/Other.4.0.0.btr")).ShouldBeTrue();
        project.Problems.ShouldBeEmpty();
    });

    [Fact]
    public Task TheWindowKeepsOnlyWhatDiffersAndWhatWasSetInXLodGenItself() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        new TerrainViewModel(["One", "Two"], TerrainSettings.Default).Settings.ShouldBe(TerrainSettings.Default);
        // a size the list does not have, and a mix of formats
        var before = new TerrainSettings
        {
            Worlds = ["Two"],
            Options = new Dictionary<string, string> { ["TerrainDiffuseSizeLOD4"] = "768", ["TerrainDiffuseCompLOD32"] = "200", ["TerrainHideQuads"] = "1" },
        };
        var settings = new TerrainViewModel(["One", "Two"], before);
        settings.Settings.ShouldBe(before);
        var window = new TerrainWindow(settings);
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<ComboBox>().Count() == 12, "the levels").ConfigureAwait(true);
        window.GetVisualDescendants().OfType<ComboBox>().Count(c => c.SelectedItem is null).ShouldBe(0);
        settings.Settings.ShouldBe(before);

        settings.Levels[0].Color = "512";
        settings.Levels[3].Quality = "2";
        settings.Options.Single(o => o.Name == Strings.TerrainBake).IsOn = false;
        settings.Settings.Options.ShouldBe(
            new Dictionary<string, string> { ["TerrainQualityLOD32"] = "2", ["TerrainDiffuseCompLOD32"] = "200", ["TerrainHideQuads"] = "1", ["TerrainNormalBakeMaps"] = "0" }, ignoreOrder: true);
        settings.Options.Single(o => o.Name == Strings.TerrainSmall).IsOn = true;
        settings.Settings.Options.Count(o => o.Key.Contains("Comp", StringComparison.Ordinal) && o.Value == TerrainOptions.Small).ShouldBe(8);

        settings.Worlds.None.Execute().Subscribe();
        window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "Use").IsEffectivelyEnabled.ShouldBeFalse();
        settings.Worlds.IsTold = true;
        window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "Use").IsEffectivelyEnabled.ShouldBeTrue();
        settings.Settings.Worlds.ShouldBeNull();
        errors.Logged.ShouldBeEmpty();
        window.Close();
    });
}
