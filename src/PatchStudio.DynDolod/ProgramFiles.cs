// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;

namespace PatchStudio.DynDolod;

/// <summary>The files a program in a folder of its own is made of.</summary>
internal static class ProgramFiles
{
    // what runs leave there, and mod managers the Wine they run it with
    private static readonly string[] NotParts = ["Logs", "Cache", "drive_c", "pfx"];

    /// <param name="folder">The program's folder.</param>
    /// <param name="outputs">The folders in it that runs write what they make into.</param>
    /// <returns>Their paths in it.</returns>
    public static IEnumerable<string> In(string folder, IEnumerable<string> outputs)
    {
        HashSet<string> not = [with(StringComparer.OrdinalIgnoreCase), .. NotParts, .. outputs];
        IEnumerable<string> Under(string at) => Directory.EnumerateFiles(at).Concat(Directory.EnumerateDirectories(at)
            .Where(d => !not.Contains(Path.GetFileName(d)) && !File.GetAttributes(d).HasFlag(FileAttributes.ReparsePoint)).SelectMany(Under));
        return Under(folder).Select(f => Path.GetRelativePath(folder, f));
    }

    /// <summary>Tells a program from any other version of it.</summary>
    public static string Version(string program)
    {
        using var content = File.OpenRead(program);
        return Convert.ToHexStringLower(SHA256.HashData(content))[..16];
    }
}
