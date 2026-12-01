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

    // the tree of docks and panels: kinds, ids, proportions and the tab each shows
    private static string Shape(IDockable dockable) => dockable switch
    {
        IProportionalDockSplitter => "|",
        IDock dock => string.Create(CultureInfo.InvariantCulture,
            $"{dock.GetType().Name}:{dock.Id}@{dock.Proportion}>{dock.ActiveDockable?.Id}({string.Join(",", (dock.VisibleDockables ?? []).Select(Shape))})"),
        _ => $"{dockable.GetType().Name}:{dockable.Id}",
    };
}
