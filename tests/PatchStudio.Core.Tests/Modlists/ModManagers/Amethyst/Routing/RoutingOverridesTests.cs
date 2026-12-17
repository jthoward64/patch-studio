// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.ModManagers.Amethyst;
using Shouldly;
using static PatchStudio.Tests.Support.TestAmethyst;

namespace PatchStudio.Core.Tests.Modlists.ModManagers.Amethyst.Routing;

public sealed class RoutingOverridesTests
{
    [Fact]
    public void RoutingOverridesDisableEditAddAndRetire()
    {
        using var tree = new TempTree();
        var staging = Staging(tree, Skyrim, /*lang=json*/ """{"profile_settings": {"game_path": "/stock", "profile_specific_mods": true}}""", "+Mod\n");
        Config(tree, Skyrim, "{}", /*lang=json*/ """
            {
              "version": 1,
              "rules": [
                {"id": "skyrim_se:e39e7c9da11d", "defaults": {"dest": "Data/SKSE/Plugins/CharGen/Presets", "extensions": [".jslot"], "flatten": true},
                 "edits": {}, "disabled": true, "moved": false},
                {"id": "skyrim_se:112bbe22ee8d", "defaults": {"dest": "", "folders": ["enbseries"], "flatten": true},
                 "edits": {"dest": "Data/ENB"}, "disabled": false, "moved": false},
                {"id": "user:1", "defaults": null, "edits": {"dest": "Data/Interface/Icons", "extensions": [".svg"], "flatten": true},
                 "disabled": false, "moved": false},
                {"id": "skyrim_se:retired", "defaults": {"dest": "", "extensions": [".txt"], "flatten": true},
                 "edits": {"loose_only": true}, "disabled": false, "moved": false},
                {"id": "skyrim_se:gone", "defaults": {"dest": "", "extensions": [".log"], "flatten": true},
                 "edits": {}, "disabled": false, "moved": false}
              ]
            }
            """);
        var mod = $"{Skyrim}/profiles/P/mods/Mod";
        tree.File($"{mod}/Presets/Aen.jslot");
        tree.File($"{mod}/x/enbseries/effect.fx");
        tree.File($"{mod}/art/icons/sword.svg");
        tree.File($"{mod}/notes.txt");
        tree.File($"{mod}/docs/notes.txt");
        tree.File($"{mod}/docs/notes.log");
        tree.File($"{mod}/d3d11.dll");

        var index = DataFileIndex.Build(AmethystSource.FromProfile(staging, "P", tree.Path("config")));

        index.Files.Select(f => f.Path).ShouldBe(
        [
            "Presets/Aen.jslot",
            "ENB/enbseries/effect.fx",
            "Interface/Icons/sword.svg",
            "docs/notes.txt",
            "docs/notes.log",
        ], ignoreOrder: true);
    }
}
