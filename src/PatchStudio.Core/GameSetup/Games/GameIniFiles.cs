// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Core.GameSetup.Games;

internal static class GameIniFiles
{
    /// <summary>The INI files the game reads, lowest priority first.</summary>
    /// <param name="release">The game.</param>
    /// <param name="gameDirectory">The game's install folder, holding its default INI.</param>
    /// <param name="iniDirectory">Folder holding the user's INIs; only the defaults are read when null.</param>
    public static IReadOnlyList<string> Find(GameRelease release, string gameDirectory, string? iniDirectory)
    {
        var name = GameInfo.Of(release).IniName;
        var files = new List<string> { Path.Combine(gameDirectory, name + "_Default.ini") };
        if (iniDirectory is not null)
        {
            files.Add(FindIgnoringCase(iniDirectory, name + ".ini"));
            files.Add(FindIgnoringCase(iniDirectory, name + "Custom.ini"));
        }
        return files;
    }

    private static string FindIgnoringCase(string directory, string fileName)
    {
        var exact = Path.Combine(directory, fileName);
        return File.Exists(exact) || !Directory.Exists(directory)
            ? exact
            : Directory.EnumerateFiles(directory).FirstOrDefault(f => Path.GetFileName(f).Equals(fileName, StringComparison.OrdinalIgnoreCase)) ?? exact;
    }
}
