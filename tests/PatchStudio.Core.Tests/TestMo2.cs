// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Tests;

/// <summary>Mod Organizer 2 instances for tests: instance in <c>MO2</c>, profile <c>P</c>, game in <c>game</c>.</summary>
internal static class TestMo2
{
    /// <returns>The instance's <c>ModOrganizer.ini</c>.</returns>
    public static string Instance(TempTree tree, string modList, string extraIni = "")
    {
        tree.Dir("game/Data");
        tree.File("MO2/profiles/P/modlist.txt", modList);
        var game = OperatingSystem.IsWindows() ? tree.Path("game") : "Z:" + tree.Path("game").Replace('/', '\\');
        return tree.File(
            "MO2/ModOrganizer.ini",
            $"[General]\ngameName=Skyrim Special Edition\ngamePath=@ByteArray({game.Replace("\\", "\\\\", StringComparison.Ordinal)})\n{extraIni}");
    }
}
