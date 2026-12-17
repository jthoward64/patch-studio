// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;

namespace PatchStudio.PgPatcher;

/// <summary>An installed PGPatcher.</summary>
/// <param name="Path">Its <c>.exe</c>.</param>
public sealed record PgPatcherProgram(string Path)
{
    public const string FileName = "PGPatcher.exe";

    private static readonly HashSet<string> NotParts = [with(StringComparer.OrdinalIgnoreCase), "cfg", "log"];

    // folders in a Wine prefix, in Proton's folder of one, and in an output
    private static readonly string[] Inside = ["drive_c", "pfx", "meshes"];

    /// <summary>The folder it is in, with everything it needs.</summary>
    public string Folder => System.IO.Path.GetDirectoryName(Path)!;

    /// <summary>Tells it from any other version of it.</summary>
    public string Version()
    {
        using var content = File.OpenRead(Path);
        return Convert.ToHexStringLower(SHA256.HashData(content))[..16];
    }

    /// <summary>The files it is made of, by their path in its folder.</summary>
    public IEnumerable<string> Files()
    {
        var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
        return Directory.EnumerateFiles(Folder).Concat(Directory.EnumerateDirectories(Folder).Where(IsPart).SelectMany(d => Directory.EnumerateFiles(d, "*", options)))
            .Where(f => !f.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase)).Select(f => System.IO.Path.GetRelativePath(Folder, f));
    }

    // it keeps its settings, logs and output there by default, and mod managers the Wine they run it with
    private static bool IsPart(string folder) =>
        !NotParts.Contains(System.IO.Path.GetFileName(folder)) && !Inside.Any(i => Directory.Exists(System.IO.Path.Combine(folder, i)));

    /// <summary>The one a mod manager installed; null when none did.</summary>
    /// <param name="applications">The folders mod managers install programs in.</param>
    public static PgPatcherProgram? Find(IEnumerable<string> applications)
    {
        ArgumentNullException.ThrowIfNull(applications);
        return applications.Select(a => System.IO.Path.Combine(a, "PGPatcher", FileName)).FirstOrDefault(File.Exists) is { } path ? new(path) : null;
    }
}
