// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.ModManagers.Amethyst.Routing;

/// <summary>Amethyst's built-in rules per game (<c>skyrim_se.py</c>, <c>fallout_4.py</c>; saves rule from <c>fallout_3.py</c>).</summary>
internal static class BuiltInRoutingRules
{
    /// <param name="gameName">Amethyst's name for the game.</param>
    public static List<RoutingRule> For(string gameName) => gameName switch
    {
        "Skyrim Special Edition" =>
        [
            new("skyrim_se:37111f7bfb46", "") { Filenames = ["d3dx9_42.dll"], Flatten = true },
            new("skyrim_se:a84e7a154053", "") { Filenames = ["skse64_1*.dll"], Flatten = true, LooseOnly = true },
            new("skyrim_se:e772bb9074f3", "") { Filenames = ["skse64_loader.exe"], Flatten = true, LooseOnly = true },
            new("skyrim_se:44bc033720c3", "") { Filenames = ["d3dcompiler_47.dll"], Flatten = true, LooseOnly = true },
            new("skyrim_se:e39e7c9da11d", "Data/SKSE/Plugins/CharGen/Presets") { Extensions = [".jslot"], Flatten = true },
            new("skyrim_se:92efaebf878e", "") { Filenames = ["d3d11.dll", "d3dcompiler_46e.dll", "enblocal.ini", "enbseries.ini"], Flatten = true },
            new("skyrim_se:112bbe22ee8d", "") { Folders = ["enbseries"], Flatten = true },
            new("fallout_3:7dd628b5eb3e", "Saves") { Extensions = [".ess"], Flatten = true, ToPrefix = true },
        ],
        "Fallout 4" =>
        [
            new("fallout_4:21658df1edd5", "") { Filenames = ["f4se_loader.exe"], Flatten = true, LooseOnly = true },
            new("fallout_4:952082ae0722", "") { Filenames = ["f4se*.dll"], Flatten = true, LooseOnly = true },
            new("fallout_4:42b2892ccb1f", "") { Folders = ["Data"], Flatten = true, LooseOnly = true },
            new("fallout_4:1787289cbcae", "") { Filenames = ["CustomControlMap.txt"], Flatten = true, LooseOnly = true },
            new("fallout_3:7dd628b5eb3e", "Saves") { Extensions = [".fos"], Flatten = true, ToPrefix = true },
        ],
        _ => [],
    };
}
