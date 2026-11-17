// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Export;

public static class FileNames
{
    // what Windows refuses in a name, wherever the export is written
    private static readonly char[] Invalid = ['<', '>', ':', '"', '/', '\\', '|', '?', '*'];

    /// <summary>The name with what a file or folder name cannot hold replaced by <c>_</c>.</summary>
    public static string Safe(string name) => string.Concat(name.Select(c => c < ' ' || Invalid.Contains(c) ? '_' : c)).Trim();
}
