// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.DynDolod;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.DynDolod;
using Shouldly;

namespace PatchStudio.Tests.DynDolod;

/// <summary>Grass cache layers from the Layers panel, with a script in the place of FasterNGIO.</summary>
public sealed class GrassRunnerTests
{
    [Fact]
    public Task ALayerIsAddedGeneratedAndSaysWhichWorldsItHasNoGrassFor() => Headless.Run(async () =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the program is a shell script");
        using var game = new SkyrimMo2();
        var tamriel = game.Master.Worldspaces.AddNew("Tamriel");
        game.Master.Worldspaces.AddNew("Other");
        game.Master.Worldspaces.AddNew("City").Parent = new WorldspaceParent { Worldspace = tamriel.ToLink<IWorldspaceGetter>(), Flags = WorldspaceParent.Flag.UseLandData };
        game.Files("Land", "meshes/landscape/grass/grass.nif", "grass");
        game.Files("Land", "SKSE/Plugins/GrassControl.ini", "[GrassConfig]\nSkip-pregenerate-world-spaces = Other\n");
        var program = FakeFasterNgio.Write(game.Tree);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        string? kept = null;
        project.DynDolod = new([]) { Grass = new(() => kept, p => kept = p), GrassCache = game.Tree.Path("cache") };
        IReadOnlyList<string>? told = null;
        var custom = false;
        using var setting = project.AskDynDolod.Grass.RegisterHandler(context =>
        {
            told ??= [.. context.Input.Worlds.Worlds.Where(w => w.IsOn).Select(w => w.Name)];
            context.Input.Worlds.IsCustom = custom;
            context.SetOutput(true);
        });
        var downloads = false;
        using var picking = project.AskProgram.RegisterHandler(context =>
        {
            downloads = context.Input.HasDownload;
            context.SetOutput(program);
        });
        using var making = project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(true));
        var notices = new List<string>();
        using var telling = project.ShowNotice.RegisterHandler(context =>
        {
            notices.Add($"{context.Input.Title}: {string.Join('|', context.Input.Lines)}");
            context.SetOutput(System.Reactive.Unit.Default);
        });
        LayerRow? Found() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsGrass);
        Task Tagged(string? tag) => Ui.Until(() => Found()?.Build is { } build && build.Tag == tag, $"the tag {tag}", () => $"{Found()?.Build}; {string.Join("; ", project.Problems.Select(p => p.Text))}");

        await project.Layers.AddGrass.Execute().ToTask().ConfigureAwait(true);
        await Tagged(Strings.LayerNotBuilt).ConfigureAwait(true);
        (kept, downloads, Found()!.IsLod, Found()!.IsBuilt, Found()!.Reruns).ShouldBe((program, true, false, true, false));
        told.ShouldBe(["City", "Tamriel"]);
        project.Session!.Project.Layers.Single(l => l.Grass is not null).Grass.ShouldBe(GrassSettings.Default);

        await project.Layers.GenerateLod.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);
        File.Exists(game.Tree.Path("MO2/mods/Test/Grass/Tamrielx0000y0000.cgid")).ShouldBeTrue();
        notices.ShouldBe([$"{Strings.GrassNoticeTitle}: {Formats.Format(Formats.GrassSkipped, "City")}|odd grass"]);

        custom = true;
        await project.Layers.SetLod.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(Strings.PgPatcherOutOfDate).ConfigureAwait(true);
        project.Session!.Project.Layers.Single(l => l.Grass is not null).Grass.ShouldBe(new GrassSettings { Worlds = ["City", "Tamriel"] });
        project.Problems.ShouldBeEmpty();
    });

    [Fact]
    public Task TheWindowKeepsWhatIsChosenAndCannotBeSavedWithoutAWorld() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        var worlds = new GrassWorlds(["One", "Two"], ["Two"], []);
        new GrassViewModel(worlds, GrassSettings.Default).Settings.ShouldBe(GrassSettings.Default);
        var before = new GrassSettings { Worlds = ["One"], AsInGame = true, OnGraphicsCard = true };
        var settings = new GrassViewModel(worlds, before);
        settings.Settings.ShouldBe(before);
        var window = new GrassWindow(settings);
        window.Show();
        CheckBox Box(string name) => window.GetVisualDescendants().OfType<CheckBox>().Single(b => b.Name == name);
        Button Use() => window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "Use");
        await Ui.Until(() => window.GetVisualDescendants().OfType<CheckBox>().Count() == 4, "the worlds").ConfigureAwait(true);

        Box("AsInGame").IsChecked = false;
        settings.Settings.ShouldBe(before with { AsInGame = false });
        settings.Worlds.None.Execute().Subscribe();
        Use().IsEffectivelyEnabled.ShouldBeFalse();
        settings.Worlds.IsTold = true;
        Use().IsEffectivelyEnabled.ShouldBeTrue();
        Box("OnGraphicsCard").IsChecked = false;
        settings.Settings.ShouldBe(GrassSettings.Default);
        errors.Logged.ShouldBeEmpty();
        window.Close();
    });
}
