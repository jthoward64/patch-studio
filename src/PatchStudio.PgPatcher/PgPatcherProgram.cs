// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;

namespace PatchStudio.PgPatcher;

/// <summary>PGPatcher's command-line program, which runs it without its window.</summary>
/// <param name="Path">The program, with its libraries beside it.</param>
public sealed record PgPatcherProgram(string Path)
{
    /// <summary>The one built with PatchStudio, beside it.</summary>
    public static PgPatcherProgram Shipped { get; } =
        new(System.IO.Path.Combine(AppContext.BaseDirectory, "pgpatcher", OperatingSystem.IsWindows() ? "pgtools.exe" : "pgtools"));

    /// <summary>The folder it is in, with everything it needs.</summary>
    public string Folder => System.IO.Path.GetDirectoryName(Path)!;

    /// <summary>Tells it from any other build of it, by every file in its folder.</summary>
    public string Version()
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var file in Directory.EnumerateFiles(Folder, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            hash.AppendData(System.Text.Encoding.UTF8.GetBytes(System.IO.Path.GetRelativePath(Folder, file) + "\0"));
            using var content = File.OpenRead(file);
            hash.AppendData(SHA256.HashData(content));
        }
        return Convert.ToHexStringLower(hash.GetHashAndReset())[..16];
    }
}
