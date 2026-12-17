// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.ModManagers;
using PatchStudio.Core.Modlists.ModManagers.Amethyst;
using Shouldly;
using static PatchStudio.Tests.Support.TestAmethyst;

namespace PatchStudio.Core.Tests.Modlists.ModManagers.Amethyst;

public sealed class AmethystSourceTests
{
    [Fact]
    public void ProfileGamePathWinsOverPathsJson()
    {
        using var tree = new TempTree();
        var staging = Staging(tree, Skyrim, /*lang=json*/ """{"profile_settings": {"game_path": "/stock", "profile_specific_mods": true}}""");
        Config(tree, Skyrim, /*lang=json*/ """{"game_path": "/steam", "plugins_txt_filename": "Plugins.txt"}""");

        var source = AmethystSource.FromProfile(staging, "P", tree.Path("config"));

        source.Layers[0].Root.ShouldBe(Path.Combine("/stock", "Data"));
        source.PluginsFile.ShouldBe(tree.Path($"{Skyrim}/profiles/P/plugins.txt"));
        source.Layers[^1].Root.ShouldBe(tree.Path($"{Skyrim}/profiles/P/overwrite"));
    }

    [Fact]
    public void AProfilesPinnedPrefixWinsOverPathsJsonUnlessItClearedIt()
    {
        using var tree = new TempTree();
        var staging = Staging(tree, Skyrim, /*lang=json*/ """{"profile_settings": {"prefix_path": "/pinned"}}""");
        Config(tree, Skyrim, /*lang=json*/ """{"game_path": "/steam", "prefix_path": "/pfx"}""");

        AmethystSource.FromProfile(staging, "P", tree.Path("config")).IniFiles[1].ShouldBe(MyGamesIni("/pinned"));

        tree.File($"{Skyrim}/profiles/P/profile_state.json", /*lang=json*/ """{"profile_settings": {"prefix_path_cleared": true}}""");
        AmethystSource.FromProfile(staging, "P", tree.Path("config")).IniFiles.ShouldNotContain(f => f.StartsWith("/pfx", StringComparison.Ordinal));
    }

    [Fact]
    public void TheDefaultProfileTakesItsPathsFromPathsJsonAlone()
    {
        using var tree = new TempTree();
        var staging = Staging(tree, Skyrim, "{}");
        tree.File($"{Skyrim}/profiles/default/profile_state.json", /*lang=json*/ """
            {"profile_settings": {"game_path": "/stock", "prefix_path": "/pinned", "profile_ini_files": true}}
            """);
        tree.File($"{Skyrim}/profiles/default/modlist.txt");
        Config(tree, Skyrim, /*lang=json*/ """{"game_path": "/steam", "prefix_path": "/pfx"}""");

        var source = AmethystSource.FromProfile(staging, "default", tree.Path("config"));

        source.Layers[0].Root.ShouldBe(Path.Combine("/steam", "Data"));
        source.IniFiles[1].ShouldBe(MyGamesIni("/pfx"));
        source.PluginsFile.ShouldBe(tree.Path($"{Skyrim}/profiles/default/plugins.txt"));
    }

    [Fact]
    public void SharedModsFolderWithoutProfileSpecificMods()
    {
        using var tree = new TempTree();
        var staging = Staging(tree, Skyrim, "{}", "+Mod\n");
        tree.Dir($"{Skyrim}/mods/Mod");
        Config(tree, Skyrim, /*lang=json*/ """{"game_path": "/steam"}""");

        var source = AmethystSource.FromProfile(staging, "P", tree.Path("config"));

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

        Should.Throw<ProblemException>(() => AmethystSource.FromProfile(staging, "P", tree.Path("config"))).Problem.ShouldBe(new NoGamePath("P"));
    }

    [Fact]
    public void IniFilesComeFromTheProfileOrThePrefix()
    {
        using var tree = new TempTree();
        var staging = Staging(tree, Skyrim, /*lang=json*/ """{"profile_settings": {"game_path": "/stock", "profile_ini_files": true}}""");
        tree.File($"{Skyrim}/profiles/P/ini files/skyrim.ini");
        Config(tree, Skyrim, /*lang=json*/ """{"prefix_path": "/pfx", "profile_ini_files": false}""");

        AmethystSource.FromProfile(staging, "P", tree.Path("config")).IniFiles.ShouldBe(
        [
            Path.Combine("/stock", "Skyrim_Default.ini"),
            tree.Path($"{Skyrim}/profiles/P/ini files/skyrim.ini"),
            tree.Path($"{Skyrim}/profiles/P/ini files/SkyrimCustom.ini"),
        ], TempTree.PathComparer);

        tree.File($"{Skyrim}/profiles/P/profile_state.json", /*lang=json*/ """{"profile_settings": {"game_path": "/stock"}}""");
        AmethystSource.FromProfile(staging, "P", tree.Path("config")).IniFiles[1]
            .ShouldBe(Path.Combine("/pfx", "drive_c", "users", "steamuser", "Documents", "My Games", Skyrim, "Skyrim.ini"));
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

        var source = AmethystSource.FromProfile(staging, "P", tree.Path("config"));

        source.Layers.Single(l => l.Name == "Grouped").Mod.ShouldBe(
            new ModMetadata("Grouped") { NexusId = 133408, Version = "1.2" });
        source.Layers.Single(l => l.Name == "Named").Mod.ShouldBe(new ModMetadata("Named"));
    }

    private static string MyGamesIni(string prefix) => Path.Combine(prefix, "drive_c", "users", "steamuser", "Documents", "My Games", Skyrim, "Skyrim.ini");
}
