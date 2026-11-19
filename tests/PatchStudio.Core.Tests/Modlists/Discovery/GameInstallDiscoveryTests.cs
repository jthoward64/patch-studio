// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Modlists.Sources;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Discovery;

public sealed class GameInstallDiscoveryTests
{
    [Fact]
    public void ProtonPrefixIsTheGamesInItsLibrary()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows games run without a prefix");

        var install = GameInstall.At(GameInfo.Of(GameRelease.SkyrimSE), "/lib/steamapps/common/Skyrim Special Edition");

        install.WinePrefix.ShouldBe("/lib/steamapps/compatdata/489830/pfx");
        install.PluginsFile.ShouldBe("/lib/steamapps/compatdata/489830/pfx/drive_c/users/steamuser/AppData/Local/Skyrim Special Edition/plugins.txt");
        install.IniDirectory.ShouldBe("/lib/steamapps/compatdata/489830/pfx/drive_c/users/steamuser/Documents/My Games/Skyrim Special Edition");
    }

    [Fact]
    public void FindsTheGameDataAndVortexWhenItDeployed()
    {
        using var tree = new TempTree();
        tree.Dir("skyrim/Data");
        tree.File("fallout/Data/vortex.deployment.json", "{}");
        var skyrim = new GameInstall(GameInfo.Of(GameRelease.SkyrimSE), tree.Path("skyrim"), "/pfx");
        var fallout = new GameInstall(GameInfo.Of(GameRelease.Fallout4), tree.Path("fallout"), "/pfx");

        var found = GameInstallDiscovery.Find([skyrim, fallout]).ToList();

        found.Select(m => (m.Source.GetType(), m.Source.ReadGame())).ShouldBe(
        [
            (typeof(GameDataFolder), GameRelease.SkyrimSE),
            (typeof(GameDataFolder), GameRelease.Fallout4),
            (typeof(VortexDeployment), GameRelease.Fallout4),
        ]);
        found.ShouldAllBe(m => m.Name == null);
        found[2].Source.ShouldBe(new VortexDeployment(GameRelease.Fallout4, fallout.Directory, fallout.PluginsFile, "/pfx", fallout.IniDirectory));
    }
}
