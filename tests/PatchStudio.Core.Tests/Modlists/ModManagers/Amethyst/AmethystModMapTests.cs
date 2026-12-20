// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.ModManagers.Amethyst;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;
using static PatchStudio.Tests.Support.TestAmethyst;

namespace PatchStudio.Core.Tests.Modlists.ModManagers.Amethyst;

public sealed class AmethystModMapTests
{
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
            """.Replace("GAME", tree.Path("game").Replace("\\", "\\\\", StringComparison.Ordinal), StringComparison.Ordinal), "+Mod\n+ENB\n+Wrapped\n");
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

        var index = DataFileIndex.Build(AmethystSource.FromProfile(staging, "P", tree.Path("config")));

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

        var index = DataFileIndex.Build(AmethystSource.FromProfile(staging, "P", tree.Path("config")));

        index.Files.Select(f => f.Path).ShouldBe(["meshes/a.nif", "textures/Data/t.dds"], ignoreOrder: true);
        index.GameFiles.ShouldBe(["f4se_1_10.dll"]);
    }

    [Fact]
    public void FoldersDroppedFromEveryModAreGoneBeforeRoutingAndIgnoringAndALoaderRoutedToTheGameFolderIsAmongItsFiles()
    {
        using var tree = new TempTree();
        tree.File($"{Mod}/Data/meshes/a.nif");
        tree.File($"{Mod}/data/Oblivion/textures/t.dds");
        tree.File($"{Mod}/Data/skse64_loader.exe");
        tree.File($"{Mod}/meshes/Data/b.nif");

        Paths(tree).ShouldBe(["meshes/a.nif", "textures/t.dds", "meshes/Data/b.nif"], ignoreOrder: true);
        DataFileIndex.Build(Profile(tree, "+Mod\n")).GameFiles.ShouldBe(["skse64_loader.exe"]);
        var data = GameData.Load(Profile(tree, "+Mod\n"));
        new ModlistContext(data, new RecordResolver(data, RecordKinds.For(data.Source.Release)).Catalog(RecordKinds.For(data.Source.Release).Single(k => k.Name == "Keyword")))
            .GameFolderFiles.ShouldContain("skse64_loader.exe");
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

        var index = DataFileIndex.Build(AmethystSource.FromProfile(staging, "P", tree.Path("config")));

        index.Files.Select(f => f.Path).ShouldBe(["kept.esp"]);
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

        var index = DataFileIndex.Build(AmethystSource.FromProfile(staging, "P", tree.Path("config")));

        index.Files.Select(f => (f.Path, f.Layer.Kind)).ShouldBe(
            [("real.esp", DataLayerKind.Game), ("plugin.esp", DataLayerKind.Mod)], ignoreOrder: true);
    }
}
