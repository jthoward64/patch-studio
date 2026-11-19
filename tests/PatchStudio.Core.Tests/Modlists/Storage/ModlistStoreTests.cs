// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Modlists.Storage;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Storage;

public sealed class ModlistStoreTests
{
    private const string Id = "0f8fad5b-d9cb-469f-a165-70867728950e";

    [Fact]
    public void RoundTripsEverySource()
    {
        using var tree = new TempTree();
        var path = tree.Path("config/modlists.xml");
        Modlist[] modlists =
        [
            new(Guid.NewGuid(), "MO2", new Mo2Profile("/mo2/ModOrganizer.ini", "Default"), ["Old Patch", "Lies"]),
            new(Guid.NewGuid(), "Amethyst", new AmethystProfile("/staging/Skyrim Special Edition", "P"), []),
            new(Guid.NewGuid(), "Amethyst config", new AmethystProfile("/staging/Fallout 4", "P", "/config"), []),
            new(Guid.NewGuid(), "Vortex", new VortexDeployment(GameRelease.SkyrimSE, "/game", "/plugins.txt", "/prefix", "/inis"), []),
            new(Guid.NewGuid(), "Vortex native", new VortexDeployment(GameRelease.Fallout4, "/game", "/plugins.txt"), []),
            new(Guid.NewGuid(), "Vanilla", new GameDataFolder(GameRelease.SkyrimSE, "/game", "/plugins.txt", "/inis"), ["x"], Starred: true),
        ];
        var starred = Guid.NewGuid();

        ModlistStore.Save(path, new StoredModlists(modlists, [starred], ReadOnly: false));
        var stored = ModlistStore.Load(path).Unwrap();

        stored.ReadOnly.ShouldBeFalse();
        stored.Modlists.Select(m => (m.Id, m.Name, m.Source)).ShouldBe(modlists.Select(m => (m.Id, m.Name, m.Source)));
        stored.Modlists.Select(m => string.Join('|', m.ExcludedMods)).ShouldBe(["Old Patch|Lies", "", "", "", "", "x"]);
        stored.Modlists.Select(m => m.Starred).ShouldBe([false, false, false, false, false, true]);
        stored.StarredDiscovered.ShouldBe([starred]);
    }

    [Fact]
    public void NoFileIsNoModlists()
    {
        using var tree = new TempTree();

        var stored = ModlistStore.Load(tree.Path("modlists.xml")).Unwrap();

        stored.Modlists.ShouldBeEmpty();
        stored.ReadOnly.ShouldBeFalse();
    }

    [Fact]
    public void NewerFilesAreReadOnlyAndSkipWhatTheyCannotRead()
    {
        using var tree = new TempTree();
        var path = tree.File("modlists.xml", $"""
            <modlists xmlns="urn:patchstudio:modlists" version="99">
              <modlist id="{Id}" name="Known" added="x"><mo2 instance="/mo2.ini" profile="P"/></modlist>
              <modlist id="{Guid.NewGuid()}" name="Unknown"><future/></modlist>
            </modlists>
            """);

        var stored = ModlistStore.Load(path).Unwrap();

        stored.ReadOnly.ShouldBeTrue();
        stored.Modlists.ShouldHaveSingleItem().Source.ShouldBe(new Mo2Profile("/mo2.ini", "P"));
        Should.Throw<ProblemException>(() => ModlistStore.Save(path, stored)).Problem.ShouldBeOfType<WrittenByNewer>();
    }

    [Theory]
    [InlineData($"""<modlist id="{Id}" name="A"><mo2 instance="/a" profile="P"/></modlist><modlist id="{Id}" name="B"><mo2 instance="/b" profile="P"/></modlist>""")]
    [InlineData($"""<modlist id="{Id}" name="A"><gameData release="Morrowind3" gameDirectory="/g" pluginsFile="/p"/></modlist>""")]
    [InlineData($"""<modlist id="{Id}" name="A"><future/></modlist>""")]
    [InlineData($"""<modlist id="{Id}" name="A"><exclude mod="x"/></modlist>""")]
    public void RejectsCurrentFilesItCannotRead(string modlists)
    {
        using var tree = new TempTree();
        var path = tree.File("modlists.xml", $"""<modlists xmlns="urn:patchstudio:modlists" version="0">{modlists}</modlists>""");

        ModlistStore.Load(path).Problem.ShouldNotBeNull();
    }
}
