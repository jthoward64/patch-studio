// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;

namespace PatchStudio.Core.Projects;

/// <summary>What a layer knows of one of its files without reading it.</summary>
/// <param name="Size">Its length in bytes.</param>
/// <param name="Written">When it was last written, in UTC.</param>
/// <param name="Sha256">Its content's SHA-256, in lower case hex.</param>
public sealed record LayerFile(long Size, DateTime Written, string Sha256)
{
    // the coarsest times a file system or a zip keeps
    private static readonly TimeSpan Coarsest = TimeSpan.FromSeconds(2);

    /// <summary>The file at the path as it stands on disk.</summary>
    internal static LayerFile Of(string path)
    {
        var info = new FileInfo(path);
        return new LayerFile(info.Length, info.LastWriteTimeUtc, HashOf(path));
    }

    internal static string HashOf(string path)
    {
        using var content = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(content));
    }

    /// <summary>Whether a file on disk has the size and time, told without reading it.</summary>
    internal bool Stamps(FileInfo file) => file.Exists && file.Length == Size && (file.LastWriteTimeUtc - Written).Duration() <= Coarsest;

    /// <summary>Whether a file on disk is this one, read only when its time is another.</summary>
    internal bool Is(string path) => new FileInfo(path) is { Exists: true } file && (Stamps(file) || (file.Length == Size && HashOf(path) == Sha256));
}
