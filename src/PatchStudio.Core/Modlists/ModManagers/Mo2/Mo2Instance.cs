// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Games;

namespace PatchStudio.Core.Modlists.ModManagers.Mo2;

/// <summary>A Mod Organizer 2 instance, as its <c>ModOrganizer.ini</c> describes it, with paths on this host.</summary>
internal sealed record Mo2Instance(
    GameInfo Game,
    string GameDirectory,
    string ModsDirectory,
    string ProfilesDirectory,
    string OverwriteDirectory,
    string? WinePrefix,
    IReadOnlyList<string> SkipSuffixes,
    IReadOnlyList<string> SkipDirectories,
    IReadOnlyList<string> Executables)
{
    public static Mo2Instance Load(string iniPath)
    {
        var ini = QtIni.Load(iniPath);
        var instanceDirectory = Path.GetDirectoryName(Path.GetFullPath(iniPath))!;
        var prefix = WindowsPaths.FindWinePrefix(instanceDirectory);
        var baseDir = ini.Get("Settings/base_directory") is { } configured ? WindowsPaths.ToHost(configured, prefix) : instanceDirectory;

        string Configured(string key, string defaultName)
        {
            var configured = ini.Get("Settings/" + key) ?? ("%BASE_DIR%/" + defaultName);
            return WindowsPaths.ToHost(configured.Replace("%BASE_DIR%", baseDir, StringComparison.Ordinal), prefix);
        }

        string Required(string key) => ini.Get("General/" + key) ?? throw new ProblemException(new IniKeyMissing(iniPath, key));

        var gamePath = Required("gamePath");
        return new Mo2Instance(
            GameInfo.FromManagerName(Required("gameName")),
            WindowsPaths.ToHost(gamePath, prefix),
            Configured("mod_directory", "mods"),
            Configured("profiles_directory", "profiles"),
            Configured("overwrite_directory", "overwrite"),
            prefix,
            [.. (ini.GetList("Settings/skip_file_suffixes") ?? [".mohidden"]).Where(s => s.Length > 0)],
            ini.GetList("Settings/skip_directories") ?? [".git"],
            [.. ExecutablesOf(ini, prefix)]);
    }

    // the binaries of the executables the instance lists, as QSettings writes an array: customExecutables/<n>/binary for n from 1 to size
    private static IEnumerable<string> ExecutablesOf(QtIni ini, string? prefix)
    {
        var size = int.TryParse(ini.Get("customExecutables/size"), out var count) ? count : 0;
        for (var i = 1; i <= size; i++)
        {
            if (ini.Get($"customExecutables/{i}/binary") is { Length: > 0 } binary)
            {
                yield return WindowsPaths.ToHost(binary, prefix);
            }
        }
    }
}
