// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tests.Support;

/// <summary>Mod Organizer 2 instances for tests: instance in <c>MO2</c> unless given, profile <c>P</c>, game in <c>game</c>.</summary>
public static class TestMo2
{
    /// <returns>The instance's <c>ModOrganizer.ini</c>.</returns>
    public static string Instance(TempTree tree, string modList, string extraIni = "", string directory = "MO2", string game = "Skyrim Special Edition")
    {
        tree.Dir("game/Data");
        tree.File($"{directory}/profiles/P/modlist.txt", modList);
        var folder = OperatingSystem.IsWindows() ? tree.Path("game") : "Z:" + tree.Path("game").Replace('/', '\\');
        return tree.File(
            $"{directory}/ModOrganizer.ini",
            $"[General]\ngameName={game}\ngamePath=@ByteArray({folder.Replace("\\", "\\\\", StringComparison.Ordinal)})\n{extraIni}");
    }
}
