// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Core.Modlists;

namespace PatchStudio.DynDolod;

/// <summary>xLODGen.</summary>
/// <param name="Path">Its <c>.exe</c>.</param>
public sealed partial record TerrainProgram(string Path)
{
    public const string FileName = "xLODGenx64.exe";

    /// <summary>The folder it is in, with everything it needs.</summary>
    public string Folder => System.IO.Path.GetDirectoryName(Path)!;

    /// <summary>Tells it from any other version of it.</summary>
    public string Version() => ProgramFiles.Version(Path);

    /// <summary>The editor IDs of the worlds of a modlist that can have distant terrain, by name.</summary>
    public static IReadOnlyList<string> Worlds(GameData data) => LodInputs.Of(data).Worlds;

    /// <summary>The files it is made of, by their path in its folder.</summary>
    internal IEnumerable<string> Files() => ProgramFiles.In(Folder, []).Where(f => !Left().IsMatch(System.IO.Path.GetFileName(f)));

    // what runs write beside it
    [GeneratedRegex(@"_log\.txt$|^bugreport\.txt$|^LODGen_Terrain_", RegexOptions.IgnoreCase)]
    private static partial Regex Left();
}
