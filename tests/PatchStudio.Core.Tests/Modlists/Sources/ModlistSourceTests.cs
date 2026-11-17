// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists.Sources;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Sources;

public sealed class ModlistSourceTests
{
    [Fact]
    public void ReadsTheGameFromEachSource()
    {
        using var tree = new TempTree();
        var ini = TestMo2.Instance(tree, "");

        new Mo2Profile(ini, "P").ReadGame().ShouldBe(GameRelease.SkyrimSE);
        new Mo2Profile(tree.Path("missing.ini"), "P").ReadGame().ShouldBeNull();
        new AmethystProfile("/staging/Fallout 4/", "P").ReadGame().ShouldBe(GameRelease.Fallout4);
        new AmethystProfile("/staging/Morrowind", "P").ReadGame().ShouldBeNull();
        new VortexDeployment(GameRelease.SkyrimSE, "/game", "/plugins.txt").ReadGame().ShouldBe(GameRelease.SkyrimSE);
        new GameDataFolder(GameRelease.Fallout4, "/game", "/plugins.txt").ReadGame().ShouldBe(GameRelease.Fallout4);
    }
}
