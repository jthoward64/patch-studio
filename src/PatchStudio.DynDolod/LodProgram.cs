// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;
using PatchStudio.Core.Modlists;

namespace PatchStudio.DynDolod;

/// <summary>DynDOLOD, whose folder holds TexGen too.</summary>
/// <param name="Path">Its <c>.exe</c>.</param>
public sealed record LodProgram(string Path)
{
    public const string FileName = "DynDOLODx64.exe";

    internal const string TexGen = "TexGenx64.exe";

    private static readonly string[] Saved = ["Preset", "Default"];

    // what runs leave there, and mod managers the Wine they run it with
    private static readonly HashSet<string> NotParts = [with(StringComparer.OrdinalIgnoreCase), "Logs", "Cache", "drive_c", "pfx", .. LodFolders.Outputs];

    /// <summary>The folder it is in, with everything it needs.</summary>
    public string Folder => System.IO.Path.GetDirectoryName(Path)!;

    /// <summary>Whether TexGen is beside it.</summary>
    public bool IsWhole => File.Exists(System.IO.Path.Combine(Folder, TexGen));

    /// <summary>Tells it from any other version of it.</summary>
    public string Version()
    {
        using var content = File.OpenRead(Path);
        return Convert.ToHexStringLower(SHA256.HashData(content))[..16];
    }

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
    internal IEnumerable<string> Files()
    {
        static IEnumerable<string> In(string folder) => Directory.EnumerateFiles(folder).Concat(Directory.EnumerateDirectories(folder)
            .Where(d => !NotParts.Contains(System.IO.Path.GetFileName(d)) && !File.GetAttributes(d).HasFlag(FileAttributes.ReparsePoint)).SelectMany(In));
        return In(Folder).Select(f => System.IO.Path.GetRelativePath(Folder, f));
    }

    /// <summary>The one a mod manager installed; null when none did.</summary>
    /// <param name="applications">The folders mod managers install programs in.</param>
    public static LodProgram? Find(IEnumerable<string> applications)
    {
        ArgumentNullException.ThrowIfNull(applications);
        return applications.Select(a => System.IO.Path.Combine(a, "DynDOLOD", FileName)).FirstOrDefault(File.Exists) is { } path ? new(path) : null;
    }
}
