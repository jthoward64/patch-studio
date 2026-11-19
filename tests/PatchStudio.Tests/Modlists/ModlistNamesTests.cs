// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Modlists;
using Shouldly;

namespace PatchStudio.Tests.Modlists;

public sealed class ModlistNamesTests
{
    [Fact]
    public void NamesADiscoveredModlistAfterItsGameAndTheUsersOwnInstanceAndProfile()
    {
        ModlistNames.FromSource(new GameDataFolder(GameRelease.SkyrimSE, "/game", "/plugins.txt")).ShouldBe("Skyrim Special Edition");
        ModlistNames.FromSource(new VortexDeployment(GameRelease.Fallout4, "/game", "/plugins.txt")).ShouldBe("Fallout 4 (Vortex)");
        ModlistNames.FromSource(new Mo2Profile("/local/ModOrganizer/Skyrim/ModOrganizer.ini", "P")).ShouldBe("Skyrim / P");
        ModlistNames.FromSource(new AmethystProfile("/staging", "Wasteland")).ShouldBe("Wasteland");
        ModlistNames.Of(Modlist.Discovered(new AmethystProfile("/staging", "Wasteland")) with { Name = "Mine" }).ShouldBe("Mine");
    }

    [Fact]
    public Task ADiscoveredModlistKeepsANameOnlyOnceTheUserGivesItOne() => Headless.Run(() =>
    {
        using var tree = new TempTree();
        var discovered = Modlist.Discovered(new GameDataFolder(GameRelease.SkyrimSE, tree.Dir("game"), tree.File("plugins.txt")));
        using var dialog = new ModlistsViewModel(tree.Path("modlists.xml"), new StoredModlists([], [], ReadOnly: false), [discovered]);
        var item = dialog.Selected!;

        item.Name.ShouldBe("Skyrim Special Edition");
        item.ToModlist()!.Name.ShouldBeNull();
        item.Name = "Mine";
        item.ToModlist()!.Name.ShouldBe("Mine");
        item.Name = "Skyrim Special Edition";
        item.ToModlist()!.Name.ShouldBeNull();
        return Task.CompletedTask;
    });
}
