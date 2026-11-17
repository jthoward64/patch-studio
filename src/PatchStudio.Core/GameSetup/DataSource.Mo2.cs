// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.Core.GameSetup;

public sealed partial record DataSource
{
    public static DataSource FromMo2Instance(string iniPath, string profileName)
    {
        var ini = QtIni.Load(iniPath);
        var iniDirectory = Path.GetDirectoryName(Path.GetFullPath(iniPath))!;
        var prefix = WindowsPaths.FindWinePrefix(iniDirectory);
        var baseDir = ini.Get("Settings/base_directory") is { } configured ? WindowsPaths.ToHost(configured, prefix) : iniDirectory;

        string Configured(string key, string defaultName)
        {
            var configured = ini.Get("Settings/" + key) ?? ("%BASE_DIR%/" + defaultName);
            return WindowsPaths.ToHost(configured.Replace("%BASE_DIR%", baseDir, StringComparison.Ordinal), prefix);
        }

        var gamePath = ini.Get("General/gamePath") ?? throw new InvalidDataException($"{iniPath} has no gamePath");
        var profile = Path.Combine(Configured("profiles_directory", "profiles"), profileName);
        var rules = new Mo2Rules(
            ini.GetList("Settings/skip_file_suffixes") ?? [".mohidden"],
            ini.GetList("Settings/skip_directories") ?? [".git"]);
        return FromModManager(
            WindowsPaths.ToHost(gamePath, prefix),
            Configured("mod_directory", "mods"),
            Path.Combine(profile, "modlist.txt"),
            Configured("overwrite_directory", "overwrite"),
            Path.Combine(profile, "plugins.txt"),
            rules);
    }

    private sealed partial class Mo2Rules(IReadOnlyList<string> skipSuffixes, IReadOnlyList<string> skipDirectories)
        : IModManagerRules, IDataPathMap
    {
        public IDataPathMap OverwriteMap => this;

        public bool IgnoresFolder(string folderName) => Backup().IsMatch(folderName);

        public ModMetadata Metadata(string modName, string modRoot) => ModMetadata.Read(modName, modRoot);

        public IDataPathMap ModMap(string modName) => this;

        public string? ToDataPath(string layerPath)
        {
            if (ManagerFiles.Contains(layerPath) || layerPath.StartsWith(RootBuilderFolder, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            var segments = layerPath.Split('/');
            for (var i = 0; i < segments.Length; i++)
            {
                var segment = segments[i];
                if (skipSuffixes.Any(s => segment.EndsWith(s, StringComparison.OrdinalIgnoreCase))
                    || (i < segments.Length - 1 && skipDirectories.Any(d => segment.Equals(d, StringComparison.OrdinalIgnoreCase))))
                {
                    return null;
                }
            }
            return layerPath;
        }

        // Root Builder deploys a mod's Root folder to the game root
        private const string RootBuilderFolder = "Root/";

        [GeneratedRegex("^.*backup[0-9]*$", RegexOptions.CultureInvariant)]
        private static partial Regex Backup();
    }
}
