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

/// <summary>lodlite layers from the Layers panel, made for real on a small Skyrim game.</summary>
public sealed class LodliteRunnerTests
{
    [Fact]
    public Task ALayerIsAddedAndBuiltAndSaysWhichPluginTheGameNeeds() => Headless.Run(async () =>
    {
        Assert.SkipUnless(Mounting.Works, Mounting.Missing);
        Assert.SkipUnless(GraphicsCard.Works, GraphicsCard.Missing);
        using var tree = new TempTree();
        var game = DistantSkyrim.Game(tree);
        void Installed(Version version) => tree.File("game/Data/SKSE/Plugins/lodlite.dll", TestDll.Plugin("SKSE", TestDll.SkseData(5, 2, [], plugin: version)));
        Installed(new(0, 1, 0, 0));
        using var project = ProjectSetup.Open(Modlist.Discovered(game), kind: null);
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        project.DynDolod = new([]) { LodliteCache = tree.Path("cache") };
        List<(string? Warning, IReadOnlyList<string> Worlds)> asked = [];
        using var setting = project.AskDynDolod.Lodlite.RegisterHandler(context =>
        {
            asked.Add((context.Input.Warning, [.. context.Input.Worlds.Worlds.Select(w => w.Name)]));
            (context.Input.Saving.Build, context.Input.Trees) = (true, asked.Count == 1);
            context.SetOutput(true);
        });
        using var placing = project.BuiltMod.Folder.RegisterHandler(context => context.SetOutput(tree.Dir("mods")));
        using var making = project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(true));
        List<string> told = [];
        using var telling = project.ShowNotice.RegisterHandler(context =>
        {
            told.AddRange([context.Input.Title, .. context.Input.Rows.Select(r => r.Text)]);
            context.SetOutput(System.Reactive.Unit.Default);
        });
        LayerRow? Found() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsLodlite);
        string Problems() => string.Join("; ", project.Problems);
        Task Tagged(string? tag) => Ui.Until(() => Found()?.Build is { } build && build.Tag == tag, $"the tag {tag}", () => $"{Found()?.Build}; {Problems()}");
        string Made() => Directory.EnumerateFiles(tree.Path("mods"), "testworld.4.0.0.bto", new EnumerationOptions { RecurseSubdirectories = true, MatchCasing = MatchCasing.CaseInsensitive }).Single();
        var other = Formats.Format(Formats.LodlitePluginOther, LodlitePlugin.Wanted);

        (project.Layers.OffersLod, project.Layers.OffersEasyLodF4).ShouldBe((true, false));
        await project.Layers.AddLodlite.Execute().ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);
        Problems().ShouldBeEmpty();
        asked.Single().Warning.ShouldBe(other);
        asked.Single().Worlds.ShouldBe([DistantSkyrim.Name]);
        (Found()!.IsLod, Found()!.CanBuild, Found()!.Name).ShouldBe((true, true, "lodlite"));
        told.ShouldBe([Strings.LodNoticeTitle, other]);

        var written = File.GetLastWriteTimeUtc(Made());
        await project.Layers.BuildFreshLod.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);
        File.GetLastWriteTimeUtc(Made()).ShouldBeGreaterThan(written);

        await project.Layers.SetLod.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(Strings.ToolOutOfDate).ConfigureAwait(true);
    });

    [Fact]
    public void WhatIsWrongWithThePluginIsSaid()
    {
        using var tree = new TempTree();
        var game = DistantSkyrim.Game(tree);
        string? Warning() => LodliteRunner.PluginWarning(GameData.Load(Modlist.Discovered(game).Open().Source));

        Warning().ShouldBe(Formats.Format(Formats.LodlitePluginMissing, LodlitePlugin.Wanted));
        tree.File("game/Data/SKSE/Plugins/lodlite.dll", TestDll.Plugin("SKSE", null, query: true));
        Warning().ShouldBe(Formats.Format(Formats.LodlitePluginOther, LodlitePlugin.Wanted));
        tree.File("game/Data/SKSE/Plugins/lodlite.dll", TestDll.Plugin("SKSE", TestDll.SkseData(5, 2, [], plugin: LodlitePlugin.Wanted)));
        Warning().ShouldBeNull();
    }

    [Fact]
    public Task TheWindowKeepsWhatTheLayerSetsAndOffersOnlyWhatApplies() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        new LodliteViewModel(["One"], LodliteSettings.Default).Settings.ShouldBe(LodliteSettings.Default);
        var before = new LodliteSettings
        {
            Worlds = ["Two"],
            Terrain = false,
            VertexColors = false,
            Trees = false,
            TreeSize = 768,
            Generated = false,
            Atlas = false,
            Stitched = false,
            Map = true,
            Seasons = false,
            LargeReferences = false,
        };
        var settings = new LodliteViewModel(["One", "Two"], before);
        var window = new LodliteWindow(settings);
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<ComboBox>().Any(), "the options").ConfigureAwait(true);
        T Named<T>(string name) where T : Control => window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
        settings.Settings.ShouldBe(before);

        Named<TextBlock>("PluginWarning").IsEffectivelyVisible.ShouldBeFalse();
        (Named<ComboBox>("TreeSize").IsEffectivelyEnabled, Named<CheckBox>("VertexColors").IsEffectivelyEnabled).ShouldBe((false, false));
        (Named<CheckBox>("Trees").IsChecked, Named<CheckBox>("Terrain").IsChecked) = (true, true);
        (Named<ComboBox>("TreeSize").IsEffectivelyEnabled, Named<CheckBox>("VertexColors").IsEffectivelyEnabled).ShouldBe((true, true));
        foreach (var name in (string[])["VertexColors", "Generated", "Atlas", "Stitched", "Seasons", "LargeReferences"])
        {
            Named<CheckBox>(name).IsChecked = true;
        }
        Named<CheckBox>("Map").IsChecked = false;
        settings.Settings.ShouldBe(LodliteSettings.Default with { Worlds = before.Worlds, TreeSize = 768 });

        Named<Button>("Use").IsEffectivelyEnabled.ShouldBeTrue();
        settings.Worlds.None.Execute().Subscribe();
        Named<Button>("Use").IsEffectivelyEnabled.ShouldBeFalse();
        errors.Logged.ShouldBeEmpty();
        window.Close();
    });
}
