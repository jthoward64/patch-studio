// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.ModManagers.Amethyst;

public sealed class AmethystDeploymentTests
{
    [Fact]
    public void FilesAnotherProfileDeployedFromItsOwnModsAreNotGameData()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "creating symlinks needs a privilege on Windows");
        using var tree = new TempTree();
        tree.File($"{TestAmethyst.Skyrim}/profiles/B/mods/Other/other.esp");
        tree.File($"{TestAmethyst.Skyrim}/profiles/B/overwrite/written.esp");
        tree.File($"{TestAmethyst.Skyrim}/mods/Shared/shared.esp");
        tree.File("game/Data/real.esp");
        File.CreateSymbolicLink(tree.Path("game/Data/other.esp"), tree.Path($"{TestAmethyst.Skyrim}/profiles/B/mods/Other/other.esp"));
        File.CreateSymbolicLink(tree.Path("game/Data/written.esp"), tree.Path($"{TestAmethyst.Skyrim}/profiles/B/overwrite/written.esp"));
        File.CreateSymbolicLink(tree.Path("game/Data/shared.esp"), tree.Path($"{TestAmethyst.Skyrim}/mods/Shared/shared.esp"));

        var index = DataFileIndex.Build(TestAmethyst.Profile(tree, ""));

        index.Files.Select(f => f.Path).ShouldBe(["real.esp"]);
    }
}
