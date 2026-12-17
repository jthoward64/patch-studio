// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.ModManagers.Amethyst;

namespace PatchStudio.Tests.Support;

/// <summary>Amethyst staging folders and config for tests: profile <c>P</c>, config in <c>config</c>.</summary>
public static class TestAmethyst
{
    public const string Skyrim = "Skyrim Special Edition";

    /// <summary>The folder of a mod named <c>Mod</c> in <see cref="Profile"/>.</summary>
    public const string Mod = $"{Skyrim}/profiles/P/mods/Mod";

    /// <returns>The staging folder.</returns>
    public static string Staging(TempTree tree, string game, string profileState, string modList = "")
    {
        tree.File($"{game}/profiles/P/profile_state.json", profileState);
        tree.File($"{game}/profiles/P/modlist.txt", modList);
        tree.Dir($"{game}/profiles/P/mods");
        tree.Dir($"config/games/{game}");
        return tree.Path(game);
    }

    public static void Config(TempTree tree, string game, string paths, string? routing = null)
    {
        tree.File($"config/games/{game}/paths.json", paths);
        if (routing is not null)
        {
            tree.File($"config/games/{game}/routing_rules.json", routing);
        }
    }

    /// <summary>A Skyrim profile with its own mods folder, over the game in <c>game</c>.</summary>
    public static DataSource Profile(TempTree tree, string modList)
    {
        Staging(tree, Skyrim, $$$"""{"profile_settings": {"game_path": "{{{tree.Path("game").Replace("\\", "\\\\", StringComparison.Ordinal)}}}", "profile_specific_mods": true}}""", modList);
        return Load(tree);
    }

    /// <returns>The data paths of <see cref="Profile"/> with <see cref="Mod"/> enabled.</returns>
    public static IEnumerable<string> Paths(TempTree tree) => DataFileIndex.Build(Profile(tree, "+Mod\n")).Files.Select(f => f.Path);

    public static DataSource Load(TempTree tree, string game = Skyrim) => AmethystSource.FromProfile(tree.Path(game), "P", tree.Path("config"));
}
