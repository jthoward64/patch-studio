// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

public sealed class ProjectLayersTests
{
    private static readonly FormKey Hood = FormKey.Factory("000801:Base.esm");

    [Fact]
    public void TheEnabledLayersAreTheStacksInGameOrderThroughFoldersLeavingOutDisabledOnesAndOnesItDoesNotHold()
    {
        static RulesLayer Layer(string id) => new(id, id, EspWriter.Id, [Rule.For(new Edit(Hood, new SetName(id)))], []);
        var project = new Project(
            "P", null, [Layer("d"), Layer("c"), Layer("b"), Layer("a"), Layer("unstacked")],
            [new LayerItem("a"), new FolderItem("f", "F", [new LayerItem("b"), new LayerItem("c", Enabled: false), new FolderItem("f", "G", [new LayerItem("d")])]), new LayerItem("gone")],
            "b");

        project.Enabled(TestOrder.Plain).Select(l => l.Id).ShouldBe(["a", "b", "d"]);
        project.Actions(TestOrder.Plain).Cast<AddRule>().Select(a => ((SetName)a.Rule.Changes[0]).Name).ShouldBe(["a", "b", "d"]);
        project.Active.ShouldNotBeNull().Id.ShouldBe("b");
        (project with { ActiveLayer = "gone" }).Active.ShouldBeNull();
    }

    [Fact]
    public void ANewProjectHasOneActivePluginLayerNamedForTheProject()
    {
        var project = Project.New("Armory", null);

        var layer = project.Layers.ShouldHaveSingleItem();
        (layer.Name, layer.Target, layer.Rules.Count, layer.Created.Count).ShouldBe(("Armory", EspWriter.Id, 0, 0));
        project.Stack.ShouldBe([new LayerItem(layer.Id)]);
        project.ActiveLayer.ShouldBe(layer.Id);
    }

    [Fact]
    public void AModlistsIdentityHoldsNoPathAndNamesOnlyTheModlistOfItsGameManagerProfileAndInstance()
    {
        var mo2 = new Modlist(Guid.NewGuid(), null, new Mo2Profile("/home/u/Games/Skyrim Main/ModOrganizer.ini", "Default"), []);
        var amethyst = new Modlist(Guid.NewGuid(), null, new AmethystProfile("/home/u/.local/share/amethyst/staging/Skyrim Special Edition", "Journals"), []);

        var identity = ModlistIdentity.Of(mo2, GameRelease.SkyrimSE, "Skyrim Main: Default");

        identity.ShouldBe(new ModlistIdentity(GameRelease.SkyrimSE, ModlistManager.Mo2, "Default", "Skyrim Main", "Skyrim Main: Default"));
        ModlistIdentity.Of(amethyst, GameRelease.SkyrimSE, "Journals").ShouldBe(new ModlistIdentity(GameRelease.SkyrimSE, ModlistManager.Amethyst, "Journals", null, "Journals"));
        identity.Names(mo2, GameRelease.SkyrimSE).ShouldBeTrue();
        identity.Names(mo2 with { Name = "Renamed", Id = Guid.NewGuid() }, GameRelease.SkyrimSE).ShouldBeTrue();
        identity.Names(mo2, GameRelease.SkyrimVR).ShouldBeFalse();
        identity.Names(mo2 with { Source = new Mo2Profile("/home/u/Games/Skyrim Main/ModOrganizer.ini", "Other") }, GameRelease.SkyrimSE).ShouldBeFalse();
        identity.Names(mo2 with { Source = new Mo2Profile("/home/u/Games/Skyrim Alt/ModOrganizer.ini", "Default") }, GameRelease.SkyrimSE).ShouldBeFalse();
        identity.Names(amethyst, GameRelease.SkyrimSE).ShouldBeFalse();
    }
}
