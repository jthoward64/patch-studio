// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Dock.Model.Controls;
using Dock.Model.Core;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>Layouts written to a file and read back through a project's dock factory.</summary>
public sealed class LayoutStoreTests
{
    public static TheoryData<string> Presets => [.. LayoutLibrary.Presets];

    [Theory]
    [MemberData(nameof(Presets))]
    public Task APresetLoadsBackAsItWasSaved(string preset) => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var factory = new ProjectDockFactory(project);
        var saved = factory.Preset(preset);

        LayoutStore.Save(saved, game.Tree.Path("saved.xml")).ShouldBeTrue();

        Shape(LayoutStore.Load(factory, game.Tree.Path("saved.xml")).ShouldNotBeNull()).ShouldBe(Shape(saved));
        return Task.CompletedTask;
    });

    [Fact]
    public Task ApplyingASavedLayoutGivesEach3DViewTheSexAndCameraLinkItWasSavedWith() => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var factory = new ProjectDockFactory(project);
        var layout = factory.Preset(LayoutLibrary.StandardPreset);
        factory.InitLayout(layout);
        var mesh = (ViewModels.Models.Mesh3DViewModel)project.Panels!.For("Mesh3D")!;
        mesh.Choice = new ViewModels.Models.MeshChoice(Core.Assets.ModelPart.Addon, Mutagen.Bethesda.Plugins.Records.MaleFemaleGender.Female, null);
        mesh.LinkCamera = false;
        LayoutStore.Save(layout, game.Tree.Path("saved.xml")).ShouldBeTrue();

        mesh.Choice = new ViewModels.Models.MeshChoice(Core.Assets.ModelPart.Addon, Mutagen.Bethesda.Plugins.Records.MaleFemaleGender.Male, null);
        mesh.LinkCamera = true;
        factory.InitLayout(LayoutStore.Load(factory, game.Tree.Path("saved.xml")).ShouldNotBeNull());

        mesh.Choice!.Sex.ShouldBe(Mutagen.Bethesda.Plugins.Records.MaleFemaleGender.Female);
        mesh.LinkCamera.ShouldBeFalse();
        return Task.CompletedTask;
    });

    [Fact]
    public Task ALayoutFromBeforeTraitsWasTheDocumentIsDropped() => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        game.Tree.File("old.xml", """
            <layout version="1">
              <split id="Main" proportion="NaN" orientation="Horizontal">
                <tools id="RecordList" proportion="0.5"><panel id="Records" /><panel id="Traits" /></tools>
                <splitter />
                <tools id="Details" proportion="0.5"><panel id="Inspector" /><panel id="Previews" /><panel id="Model" /><panel id="Mesh3D" /><panel id="Texture" /></tools>
              </split>
            </layout>
            """);

        LayoutStore.Load(new ProjectDockFactory(project), game.Tree.Path("old.xml")).ShouldBeNull();
        return Task.CompletedTask;
    });

    [Fact]
    public Task ALayoutWithoutTraitsIsDroppedAndOneWithoutAToolGainsIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var factory = new ProjectDockFactory(project);
        LayoutStore.Save(factory.Preset(LayoutLibrary.StandardPreset), game.Tree.Path("full.xml")).ShouldBeTrue();
        var full = await File.ReadAllTextAsync(game.Tree.Path("full.xml"), TestContext.Current.CancellationToken).ConfigureAwait(true);
        game.Tree.File("no-traits.xml", full.Replace("<panel id=\"Traits\" />", "", StringComparison.Ordinal));
        game.Tree.File("no-texture.xml", full.Replace("<panel id=\"Texture\" />", "", StringComparison.Ordinal));

        LayoutStore.Load(factory, game.Tree.Path("no-traits.xml")).ShouldBeNull();
        var gained = LayoutStore.Load(factory, game.Tree.Path("no-texture.xml")).ShouldNotBeNull();
        ProjectDockFactory.Dockables(gained).OfType<IToolDock>().Single(d => d.VisibleDockables!.Any(p => p.Id == "Texture")).Id.ShouldBe("Details");
    });

    [Theory]
    [MemberData(nameof(Presets))]
    public Task EveryPresetPinsHealthChecksOnTheLeft(string preset) => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var layout = new ProjectDockFactory(project).Preset(preset);

        layout.LeftPinnedDockables.ShouldNotBeNull().Select(p => p.Id).ShouldBe(["Health"]);
        ProjectDockFactory.Dockables(layout).Count(p => p.Id == "Health").ShouldBe(1);
        return Task.CompletedTask;
    });

    [Fact]
    public Task HealthChecksStaysWhereItWasSavedAndALayoutWithoutItPinsItOnTheLeft() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var factory = new ProjectDockFactory(project);
        var right = factory.Preset(LayoutLibrary.StandardPreset);
        var health = right.LeftPinnedDockables![0];
        right.LeftPinnedDockables.Clear();
        right.RightPinnedDockables = factory.CreateList<IDockable>(health);
        LayoutStore.Save(right, game.Tree.Path("right.xml")).ShouldBeTrue();
        var docked = factory.Preset(LayoutLibrary.StandardPreset);
        docked.LeftPinnedDockables!.Clear();
        factory.Home(docked, ProjectDockFactory.Panel("Health")!).ShouldBeTrue();
        LayoutStore.Save(docked, game.Tree.Path("docked.xml")).ShouldBeTrue();
        var saved = await File.ReadAllTextAsync(game.Tree.Path("right.xml"), TestContext.Current.CancellationToken).ConfigureAwait(true);
        game.Tree.File("before.xml", saved.Replace("<pinned side=\"right\" panel=\"Health\" />", "", StringComparison.Ordinal));

        var loaded = LayoutStore.Load(factory, game.Tree.Path("right.xml")).ShouldNotBeNull();
        Shape(loaded).ShouldBe(Shape(right));
        loaded.RightPinnedDockables.ShouldNotBeNull().Single().Owner.ShouldBe(loaded);
        Shape(LayoutStore.Load(factory, game.Tree.Path("docked.xml")).ShouldNotBeNull()).ShouldBe(Shape(docked));
        Shape(LayoutStore.Load(factory, game.Tree.Path("before.xml")).ShouldNotBeNull()).ShouldBe(Shape(factory.Preset(LayoutLibrary.StandardPreset)));
    });

    [Fact]
    public Task ShowingAPinnedPanelSlidesItOutAndLeavesItPinned() => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var factory = new ProjectDockFactory(project);
        var layout = factory.Preset(LayoutLibrary.StandardPreset);
        factory.InitLayout(layout);

        factory.Show(layout, "Health");

        layout.PinnedDock.ShouldNotBeNull().VisibleDockables.ShouldNotBeNull().Select(p => p.Id).ShouldBe(["Health"]);
        layout.LeftPinnedDockables.ShouldNotBeNull().Select(p => p.Id).ShouldBe(["Health"]);
        return Task.CompletedTask;
    });

    // the tree of docks and panels: kinds, ids, proportions and the tab each shows, then the root's pinned panels by side
    private static string Shape(IDockable dockable) => dockable switch
    {
        IRootDock root => string.Create(CultureInfo.InvariantCulture,
            $"{root.ActiveDockable?.Id}({string.Join(",", (root.VisibleDockables ?? []).Select(Shape))}) " +
            $"left[{Ids(root.LeftPinnedDockables)}] right[{Ids(root.RightPinnedDockables)}] top[{Ids(root.TopPinnedDockables)}] bottom[{Ids(root.BottomPinnedDockables)}]"),
        IProportionalDockSplitter => "|",
        IDock dock => string.Create(CultureInfo.InvariantCulture,
            $"{dock.GetType().Name}:{dock.Id}@{dock.Proportion}>{dock.ActiveDockable?.Id}({string.Join(",", (dock.VisibleDockables ?? []).Select(Shape))})"),
        _ => $"{dockable.GetType().Name}:{dockable.Id}",
    };

    private static string Ids(IEnumerable<IDockable>? dockables) => string.Join(",", (dockables ?? []).Select(d => d.Id));
}
