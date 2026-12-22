// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists;

/// <summary>Paths relative to the data folder or a layer: <c>/</c> separated, no leading or trailing separator.</summary>
internal static class DataPath
{
    public static string Normalize(string path) => path.Replace('\\', '/').Trim('/');

    public static string FileName(string path) => path[(path.LastIndexOf('/', StringComparison.Ordinal) + 1)..];

    /// <summary>The folder holding a path, or <c>""</c> at the root.</summary>
    public static string Parent(string path) => path.LastIndexOf('/', StringComparison.Ordinal) is var slash and > 0 ? path[..slash] : "";

    /// <summary>The first folder of a path, or null for a file at the root.</summary>
    public static string? TopFolder(string path) => path.IndexOf('/', StringComparison.Ordinal) is var slash and > 0 ? path[..slash] : null;

    /// <summary>The data path of a file a record names relative to a folder of the data folder; null for none.</summary>
    /// <param name="folder">Such as <c>Meshes</c>.</param>
    /// <param name="file">Either separator; may name the folder too, or be a full path on its author's machine.</param>
    public static string? Below(string folder, string? file)
    {
        if (string.IsNullOrWhiteSpace(file))
        {
            return null;
        }
        var path = file.Replace('\\', '/').TrimStart('/');
        var inData = $"/Data/{folder}/";
        if ($"/{path}".IndexOf(inData, StringComparison.OrdinalIgnoreCase) is var at and >= 0)
        {
            return $"{folder}/{path[(at + inData.Length - 1)..]}";
        }
        return $"{folder}/{(path.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase) ? path[(folder.Length + 1)..] : path)}";
    }

    /// <summary>Whether a normalized path is in the folder, or with nested at any depth under it.</summary>
    /// <param name="path">Normalized.</param>
    /// <param name="folder">Either separator, any case; empty for the data folder.</param>
    /// <param name="nested">Whether files in the folders under it count too.</param>
    public static bool IsUnder(string path, string folder, bool nested)
    {
        var under = Normalize(folder);
        if (under.Length > 0 && !(path.Length > under.Length && path[under.Length] == '/' && path.StartsWith(under, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }
        return nested || path.IndexOf('/', under.Length == 0 ? 0 : under.Length + 1, StringComparison.Ordinal) < 0;
    }
}
