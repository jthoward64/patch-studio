// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;

namespace PatchStudio.DynDolod;

/// <summary>DynDOLOD, whose folder holds TexGen too.</summary>
/// <param name="Path">Its <c>.exe</c>.</param>
public sealed record LodProgram(string Path)
{
    public const string FileName = "DynDOLODx64.exe";

    internal const string TexGen = "TexGenx64.exe";

    private static readonly string[] Saved = ["Preset", "Default"];

    /// <summary>The folder it is in, with everything it needs.</summary>
    public string Folder => System.IO.Path.GetDirectoryName(Path)!;

    /// <summary>Whether TexGen is beside it.</summary>
    public bool IsWhole => File.Exists(System.IO.Path.Combine(Folder, TexGen));

    /// <summary>Tells it from any other version of it.</summary>
    public string Version() => ProgramFiles.Version(Path);

    /// <summary>The preset it has: the one the user saved, else the one it last ran with.</summary>
    public LodPreset Preset() => LodPreset.Read(Saved.Select(n => LodFolders.Preset(Folder, n)).FirstOrDefault(File.Exists) ?? "");

    /// <summary>TexGen's preset.</summary>
    public LodPreset TexGenPreset() => LodPreset.Read(LodFolders.Preset(Folder, "TexGen"));

    /// <summary>The editor IDs of the worlds it offers of a modlist, by name.</summary>
    public IReadOnlyList<string> Worlds(GameData data)
    {
        var ignored = Ignored();
        return [.. LodInputs.Of(data).Worlds.Where(w => !ignored.Contains(w))];
    }

    // the worlds it does not offer, as its settings list them
    private HashSet<string> Ignored()
    {
        var list = System.IO.Path.Combine(LodFolders.Settings(Folder), "Configs", "DynDOLOD_SSE_worldspace_ignore.txt");
        return File.Exists(list)
            ? File.ReadLines(list).Select(l => l.Split(';')).Where(l => l.Length > 2 && !l[0].StartsWith("//", StringComparison.Ordinal)).Select(l => l[2].Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : [];
    }

    /// <summary>The files it is made of, by their path in its folder.</summary>
    internal IEnumerable<string> Files() => ProgramFiles.In(Folder, LodFolders.Outputs);
}
