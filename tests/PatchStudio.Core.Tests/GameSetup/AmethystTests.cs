// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.GameSetup;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup;

public sealed class AmethystTests
{
    private const string Skyrim = "Skyrim Special Edition";

    [Fact]
    public void ProfileGamePathWinsOverPathsJson()
    {
        using var tree = new TempTree();
        var staging = Staging(tree, Skyrim, /*lang=json*/ """{"profile_settings": {"game_path": "/stock", "profile_specific_mods": true}}""");
        Config(tree, Skyrim, /*lang=json*/ """{"game_path": "/steam", "plugins_txt_filename": "Plugins.txt"}""");

        var source = DataSource.FromAmethyst(staging, "P", tree.Path("config"));

        source.Layers[0].Root.ShouldBe(Path.Combine("/stock", "Data"));
        source.PluginsFile.ShouldBe(tree.Path($"{Skyrim}/profiles/P/Plugins.txt"));
        source.Layers[^1].Root.ShouldBe(tree.Path($"{Skyrim}/profiles/P/overwrite"));
    }

    [Fact]
    public void SharedModsFolderWithoutProfileSpecificMods()
    {
        using var tree = new TempTree();
        var staging = Staging(tree, Skyrim, "{}", "+Mod\n");
        tree.Dir($"{Skyrim}/mods/Mod");
        Config(tree, Skyrim, /*lang=json*/ """{"game_path": "/steam"}""");

        var source = DataSource.FromAmethyst(staging, "P", tree.Path("config"));

        source.Layers[0].Root.ShouldBe(Path.Combine("/steam", "Data"));
        source.Layers[1].Root.ShouldBe(tree.Path($"{Skyrim}/mods/Mod"));
        source.Layers[2].Root.ShouldBe(tree.Path($"{Skyrim}/overwrite"));
        source.PluginsFile.ShouldBe(tree.Path($"{Skyrim}/profiles/P/plugins.txt"));
    }

    [Fact]
    public void WithoutGamePathFails()
    {
        using var tree = new TempTree();
        var staging = Staging(tree, Skyrim, "{}");

        Should.Throw<InvalidDataException>(() => DataSource.FromAmethyst(staging, "P", tree.Path("config")));
    }

    [Fact]
    public void MetadataFallsBackToProfileState()
    {
        using var tree = new TempTree();
        var staging = Staging(tree, Skyrim, /*lang=json*/ """
            {
              "profile_settings": {"game_path": "/stock", "profile_specific_mods": true},
              "group_identity_map": {"Grouped": "nexus:133408:grouped", "Named": "name:Named"},
              "mod_notes": {"Grouped": "check textures"}
            }
            """, "+Grouped\n+Named\n");
        tree.File($"{Skyrim}/profiles/P/mods/Grouped/meta.ini", "[General]\nmodid=0\nversion=1.2\n");
        tree.Dir($"{Skyrim}/profiles/P/mods/Named");

        var source = DataSource.FromAmethyst(staging, "P", tree.Path("config"));

        source.Layers.Single(l => l.Name == "Grouped").Mod.ShouldBe(
            new ModMetadata("Grouped") { NexusId = 133408, Version = "1.2", Notes = "check textures" });
        source.Layers.Single(l => l.Name == "Named").Mod.ShouldBe(new ModMetadata("Named"));
    }

    [Fact]
    public void AppliesProfileFileSettingsAndSkyrimRules()
    {
        using var tree = new TempTree();
        var staging = Staging(tree, Skyrim, /*lang=json*/ """
            {
              "profile_settings": {"game_path": "GAME", "profile_specific_mods": true},
              "excluded_mod_files": {"Mod": ["textures/cubemaps/steel_e.dds.mohidden", "and_mage_kid.ini"]},
              "root_mod_files": {"ENB": ["root/enblocal.ini"]},
              "mod_strip_prefixes": {"ENB": ["Root"], "Wrapped": ["Content"]}
            }
            """.Replace("GAME", tree.Path("game"), StringComparison.Ordinal), "+Mod\n+ENB\n+Wrapped\n");
        var mods = $"{Skyrim}/profiles/P/mods";
        tree.Dir("game/Data");
        tree.File($"{mods}/Mod/textures/cubemaps/steel_e.dds.mohidden");
        tree.File($"{mods}/Mod/textures/cubemaps/other_e.dds.mohidden");
        tree.File($"{mods}/Mod/AND_Mage_KID.ini");
        tree.File($"{mods}/Mod/meta.ini");
        tree.File($"{mods}/Mod/SKSE/Plugins/CharGen/Presets/Pack/Female/Aen.jslot");
        tree.File($"{mods}/Mod/skse64_1_6_1170.dll");
        tree.File($"{mods}/Mod/SKSE/Plugins/skse64_helper.dll");
        tree.File($"{mods}/Mod/Saves/quick.ess");
        tree.File($"{mods}/ENB/Root/enblocal.ini");
        tree.File($"{mods}/ENB/Root/enbseries/effect.fx");
        tree.File($"{mods}/ENB/Root/d3d11.dll");
        tree.File($"{mods}/Wrapped/Content/meshes/a.nif");

        var index = DataFileIndex.Build(DataSource.FromAmethyst(staging, "P", tree.Path("config")));

        index.Files.Select(f => f.Path).ShouldBe(
        [
            "textures/cubemaps/other_e.dds.mohidden",
            "SKSE/Plugins/CharGen/Presets/Aen.jslot",
            "SKSE/Plugins/skse64_helper.dll",
            "meshes/a.nif",
        ], ignoreOrder: true);
        index.TryGet("SKSE/Plugins/CharGen/Presets/Aen.jslot", out var preset).ShouldBeTrue();
        preset.LayerPath.ShouldBe("SKSE/Plugins/CharGen/Presets/Pack/Female/Aen.jslot");
        File.Exists(preset.FullPath).ShouldBeTrue();
    }

    [Fact]
    public void FalloutDataWrapperIsUnwrappedAtTheModRootOnly()
    {
        using var tree = new TempTree();
        var staging = Staging(tree, "Fallout 4", /*lang=json*/ """{"profile_settings": {"game_path": "/fo4", "profile_specific_mods": true}}""", "+Mod\n");
        tree.File("Fallout 4/profiles/P/mods/Mod/Data/meshes/a.nif");
        tree.File("Fallout 4/profiles/P/mods/Mod/textures/Data/t.dds");
        tree.File("Fallout 4/profiles/P/mods/Mod/f4se_1_10.dll");

        var index = DataFileIndex.Build(DataSource.FromAmethyst(staging, "P", tree.Path("config")));

        index.Files.Select(f => f.Path).ShouldBe(["meshes/a.nif", "textures/Data/t.dds"], ignoreOrder: true);
    }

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
                {"id": "skyrim_se:gone", "defaults": {"dest": "", "extensions": [".md"], "flatten": true},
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
        tree.File($"{mod}/docs/notes.md");
        tree.File($"{mod}/d3d11.dll");

        var index = DataFileIndex.Build(DataSource.FromAmethyst(staging, "P", tree.Path("config")));

        index.Files.Select(f => f.Path).ShouldBe(
        [
            "Presets/Aen.jslot",
            "ENB/enbseries/effect.fx",
            "Interface/Icons/sword.svg",
            "docs/notes.txt",
            "docs/notes.md",
        ], ignoreOrder: true);
    }

    [Fact]
    public void GroupLinksIntoMemberProfilesAreNotGameData()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "creating symlinks needs a privilege on Windows");
        using var tree = new TempTree();
        var staging = Staging(tree, Skyrim, /*lang=json*/ """{"profile_settings": {"game_path": "GAME", "profile_specific_mods": true}}"""
            .Replace("GAME", tree.Path("game"), StringComparison.Ordinal), "+Mod\n");
        tree.File($"{Skyrim}/profiles/Member/mods/Mod/plugin.esp");
        Directory.CreateSymbolicLink(tree.Path($"{Skyrim}/profiles/P/mods/Mod"), "../../Member/mods/Mod");
        tree.File("game/Data/real.esp");
        File.CreateSymbolicLink(tree.Path("game/Data/plugin.esp"), tree.Path($"{Skyrim}/profiles/Member/mods/Mod/plugin.esp"));
        File.CreateSymbolicLink(tree.Path("game/Data/stale.esp"), tree.Path($"{Skyrim}/profiles/Member/mods/Mod/stale.esp"));

        var index = DataFileIndex.Build(DataSource.FromAmethyst(staging, "P", tree.Path("config")));

        index.Files.Select(f => (f.Path, f.Layer.Kind)).ShouldBe(
            [("real.esp", DataLayerKind.Game), ("plugin.esp", DataLayerKind.Mod)], ignoreOrder: true);
    }

    [Fact]
    public void SkipsLinksAndScanExclusionsInsideMods()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "creating symlinks needs a privilege on Windows");
        using var tree = new TempTree();
        var staging = Staging(tree, Skyrim, /*lang=json*/ """{"profile_settings": {"game_path": "/stock", "profile_specific_mods": true}}""", "+Mod\n");
        var mod = $"{Skyrim}/profiles/P/mods/Mod";
        tree.File("outside/linked.esp");
        tree.File($"{mod}/kept.esp");
        tree.File($"{mod}/tool/prefix_proton/pfx/drive_c/x.dll");
        tree.File($"{mod}/sub/fomod/info.xml");
        tree.File($"{mod}/.mm_bundle/a.esp");
        tree.File($"{mod}/__MACOSX/b.esp");
        tree.File($"{mod}/._c.esp");
        tree.File($"{mod}/sub/meta.ini");
        tree.File($"{mod}/sub/vortex_override_instructions.json");
        File.CreateSymbolicLink(tree.Path($"{mod}/linked.esp"), tree.Path("outside/linked.esp"));
        Directory.CreateSymbolicLink(tree.Path($"{mod}/linkdir"), tree.Path("outside"));

        var index = DataFileIndex.Build(DataSource.FromAmethyst(staging, "P", tree.Path("config")));

        index.Files.Select(f => f.Path).ShouldBe(["kept.esp"]);
    }

    private static string Staging(TempTree tree, string game, string profileState, string modList = "")
    {
        tree.File($"{game}/profiles/P/profile_state.json", profileState);
        tree.File($"{game}/profiles/P/modlist.txt", modList);
        tree.Dir($"{game}/profiles/P/mods");
        tree.Dir($"config/games/{game}");
        return tree.Path(game);
    }

    private static void Config(TempTree tree, string game, string paths, string? routing = null)
    {
        tree.File($"config/games/{game}/paths.json", paths);
        if (routing is not null)
        {
            tree.File($"config/games/{game}/routing_rules.json", routing);
        }
    }
}
