// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Dock.Model.Core;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Models;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>Another 3D, texture or model panel opened beside the first, kept with the layout with its choice, and gone once closed.</summary>
public sealed class PanelCopyTests
{
    [Fact]
    public Task AnotherPanelOpensBesideTheFirstAndTheLayoutKeepsItWithItsChoice() => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var factory = new ProjectDockFactory(project);
        var layout = factory.CreateLayout();
        factory.InitLayout(layout);

        var copy = factory.Copy(layout, "Mesh3D").ShouldNotBeNull();

        (copy.Id, copy.Title).ShouldBe(("Mesh3D:2", "3D (2)"));
        copy.Owner.ShouldBeSameAs(Find(layout, "Mesh3D").Owner);
        var mesh = copy.Context.ShouldBeOfType<Mesh3DViewModel>();
        mesh.ShouldNotBeSameAs(project.Mesh3D);
        var orc = new MeshChoice(ModelPart.Addon, MaleFemaleGender.Male, "OrcRace");
        mesh.Choice = orc;
        project.Texture!.Kind = "N";
        LayoutStore.Save(layout, game.Tree.Path("saved.xml")).ShouldBeTrue();

        using var reopened = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var again = new ProjectDockFactory(reopened);
        var loaded = LayoutStore.Load(again, game.Tree.Path("saved.xml")).ShouldNotBeNull();
        again.InitLayout(loaded);
        Find(loaded, "Mesh3D:2").Title.ShouldBe("3D (2)");
        Find(loaded, "Mesh3D:2").Context.ShouldBeOfType<Mesh3DViewModel>().Choice.ShouldBe(orc);
        reopened.Mesh3D!.Choice.ShouldBeNull();
        reopened.Texture!.Kind.ShouldBe("N");
        return Task.CompletedTask;
    });

    [Fact]
    public Task ClosingAnotherPanelLetsItGoWhereTheFirstWaitsClosed() => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var factory = new ProjectDockFactory(project);
        var layout = factory.CreateLayout();
        factory.InitLayout(layout);
        var copy = factory.Copy(layout, "Texture").ShouldNotBeNull();

        factory.CloseDockable(copy);
        factory.CloseDockable(Find(layout, "Texture"));

        ProjectDockFactory.Dockables(layout).Select(d => d.Id).ShouldNotContain("Texture:2");
        layout.HiddenDockables!.Select(d => d.Id).ShouldContain("Texture");
        factory.Copy(layout, "Texture")!.Id.ShouldBe("Texture:2");
        return Task.CompletedTask;
    });

    private static IDockable Find(IDockable root, string id) => ProjectDockFactory.Dockables(root).Single(d => d.Id == id);
}
