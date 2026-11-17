// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.Core.GameSetup.ModManagers.Mo2;

/// <summary>What Mod Organizer 2 maps into the data folder from its mod and overwrite folders.</summary>
internal sealed partial class Mo2Rules(IReadOnlyList<string> skipSuffixes, IReadOnlyList<string> skipDirectories)
    : IModManagerRules, IDataPathMap
{
    // Root Builder deploys a mod's Root folder to the game root
    private const string RootBuilderFolder = "Root/";

    public IDataPathMap OverwriteMap => this;

    public bool IgnoresFolder(string folderName) => Backup().IsMatch(folderName);

    public ModMetadata Metadata(string modName, string modRoot) => MetaIni.Read(modName, modRoot);

    public IDataPathMap ModMap(string modName) => this;

    public string? ToDataPath(string layerPath)
    {
        if (ManagerFiles.Contains(layerPath) || layerPath.StartsWith(RootBuilderFolder, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }
        var segments = layerPath.Split('/');
        var hidden = segments.Any(s => skipSuffixes.Any(suffix => s.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)))
            || segments[..^1].Any(s => skipDirectories.Any(d => s.Equals(d, StringComparison.OrdinalIgnoreCase)));
        return hidden ? null : layerPath;
    }

    [GeneratedRegex("^.*backup[0-9]*$", RegexOptions.CultureInvariant)]
    private static partial Regex Backup();
}
