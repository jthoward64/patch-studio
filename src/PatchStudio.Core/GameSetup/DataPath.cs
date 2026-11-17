// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup;

/// <summary>Paths relative to the data folder or a layer: <c>/</c> separated, no leading or trailing separator.</summary>
internal static class DataPath
{
    public static string Normalize(string path) => path.Replace('\\', '/').Trim('/');

    public static string FileName(string path) => path[(path.LastIndexOf('/', StringComparison.Ordinal) + 1)..];

    /// <summary>The folder holding a path, or <c>""</c> at the root.</summary>
    public static string Parent(string path) => path.LastIndexOf('/', StringComparison.Ordinal) is var slash and > 0 ? path[..slash] : "";

    /// <summary>The first folder of a path, or null for a file at the root.</summary>
    public static string? TopFolder(string path) => path.IndexOf('/', StringComparison.Ordinal) is var slash and > 0 ? path[..slash] : null;
}
