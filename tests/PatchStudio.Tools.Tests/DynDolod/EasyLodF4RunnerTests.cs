// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.DynDolod;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.DynDolod;
using Shouldly;

namespace PatchStudio.Tests.DynDolod;

/// <summary>EasyLODF4 layers from the Layers panel, made for real on a small Fallout 4 game.</summary>
public sealed class EasyLodF4RunnerTests
{
    [Fact]
    public Task ALayerIsAddedAndBuiltAndSaysWhatItLeftOut() => Headless.Run(async () =>
    {
        Assert.SkipUnless(Mounting.Works, Mounting.Missing);
        using var tree = new TempTree();
        using var project = ProjectSetup.Open(Modlist.Discovered(DistantWorld.Game(tree)), kind: null);
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        project.DynDolod = new([]) { EasyLodF4Cache = tree.Path("cache") };
        var answers = new Queue<Action<EasyLodF4ViewModel>>([
            asked => (asked.Grass, asked.Saving.Build) = (false, true),
            asked => asked.Save = tree.Path("gone.fos"),
        ]);
        List<IReadOnlyList<string>> worlds = [];
        using var setting = project.AskDynDolod.EasyLodF4.RegisterHandler(context =>
        {
            worlds.Add([.. context.Input.Worlds.Worlds.Select(w => w.Name)]);
            answers.Dequeue()(context.Input);
            context.SetOutput(true);
        });
        using var placing = project.BuiltMod.Folder.RegisterHandler(context => context.SetOutput(tree.Dir("mods")));
        using var making = project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(true));
        List<string> told = [];
        using var telling = project.ShowNotice.RegisterHandler(context =>
        {
            told.AddRange([context.Input.Title, context.Input.Intro, .. context.Input.Rows.Select(r => r.Text)]);
            context.SetOutput(System.Reactive.Unit.Default);
        });
        LayerRow? Found() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsEasyLodF4);
        string Problems() => string.Join("; ", project.Problems);
        Task Tagged(string? tag) => Ui.Until(() => Found()?.Build is { } build && build.Tag == tag, $"the tag {tag}", () => $"{Found()?.Build}; {Problems()}");
        string Made() => Directory.EnumerateFiles(tree.Path("mods"), "testworld.4.0.0.bto", SearchOption.AllDirectories).Single();

        (project.Layers.OffersEasyLodF4, project.Layers.OffersLod).ShouldBe((true, false));
        await project.Layers.AddEasyLodF4.Execute().ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);
        Problems().ShouldBeEmpty();
        worlds[0].ShouldBe([DistantWorld.Name]);
        (Found()!.IsLod, Found()!.CanBuild, Found()!.Name).ShouldBe((true, true, "EasyLODF4"));
        told.ShouldBe([Strings.LodNoticeTitle, told[1], "TestWorld: 2 of 4 terrain tiles were skipped, because no terrain LOD texture is installed for them"]);

        var written = File.GetLastWriteTimeUtc(Made());
        await project.Layers.BuildFreshLod.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);
        File.GetLastWriteTimeUtc(Made()).ShouldBeGreaterThan(written);

        await project.Layers.SetLod.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(Strings.ToolOutOfDate).ConfigureAwait(true);
        await project.Layers.Build.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Problems.Count > 0, "the problem").ConfigureAwait(true);
        Problems().ShouldContain(tree.Path("gone.fos"));
        File.Exists(Made()).ShouldBeTrue();
    });

    [Fact]
    public void TexturesThatAreNotInstalledAreOneRowThatListsThem()
    {
        static NoticeRow[] Rows(params string[] missing) => [.. LodRunner.Made(new LodOutcome(null!, 5, [], []) { Missing = missing }, "LOD", Formats.EasyLodF4NoticeIntro).Notice?.Rows ?? []];

        Rows().ShouldBeEmpty();
        var row = Rows("textures/lod/a.dds", "textures/lod/b.dds").ShouldHaveSingleItem();
        (row.Text, row.Help).ShouldBe(("LOD textures not installed: 2", Strings.EasyLodF4MissingTexturesHelp));
        row.Details.ShouldBe(["textures/lod/a.dds", "textures/lod/b.dds"]);
    }

    [Fact]
    public Task OnlyFallout4OffersIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);

        (project.Layers.OffersEasyLodF4, project.Layers.OffersLod).ShouldBe((false, true));
    });

    [Fact]
    public Task TheWindowKeepsWhatTheLayerSetsAndOffersOnlyWhatApplies() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        new EasyLodF4ViewModel(["One"], EasyLodF4Settings.Default).Settings.ShouldBe(EasyLodF4Settings.Default);
        var before = new EasyLodF4Settings
        {
            Worlds = ["Two"],
            Terrain = false,
            Generated = false,
            Detail = GeneratedDetail.Maximum,
            TextureSize = 0,
            GrassSpacing = 128,
            GrassFullness = 1.5,
            GrassHeight = 2.5,
            GrassCarpet = false,
            GrassDebris = true,
            Save = "/saves/Quicksave0.fos",
            Settlements = false,
        };
        var settings = new EasyLodF4ViewModel(["One", "Two"], before, "/elsewhere");
        (settings.SavesFolder, settings.SaveName).ShouldBe((Path.GetDirectoryName(before.Save), "Quicksave0"));
        var window = new EasyLodF4Window(settings);
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<ComboBox>().Count() == 5, "the options").ConfigureAwait(true);
        T Named<T>(string name) where T : Control => window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
        window.GetVisualDescendants().OfType<ComboBox>().Count(c => c.SelectedItem is null).ShouldBe(0);
        settings.Settings.ShouldBe(before);

        Named<ComboBox>("Detail").IsEffectivelyEnabled.ShouldBeFalse();
        Named<CheckBox>("Generated").IsChecked = true;
        Named<ComboBox>("Detail").IsEffectivelyEnabled.ShouldBeTrue();
        Named<ComboBox>("Density").IsEffectivelyEnabled.ShouldBeTrue();
        Named<CheckBox>("Settlements").IsEffectivelyEnabled.ShouldBeTrue();
        settings.Save = null;
        Named<CheckBox>("Settlements").IsEffectivelyEnabled.ShouldBeFalse();
        Named<TextBlock>("SaveName").Text.ShouldBe(Strings.EasyLodF4SaveNone);

        Named<CheckBox>("Objects").IsChecked = false;
        Named<ComboBox>("Density").IsEffectivelyEnabled.ShouldBeFalse();
        Named<Button>("Use").IsEffectivelyEnabled.ShouldBeFalse();
        Named<CheckBox>("Terrain").IsChecked = true;
        Named<Button>("Use").IsEffectivelyEnabled.ShouldBeTrue();
        settings.Worlds.None.Execute().Subscribe();
        Named<Button>("Use").IsEffectivelyEnabled.ShouldBeFalse();
        errors.Logged.ShouldBeEmpty();
        window.Close();
    });
}
