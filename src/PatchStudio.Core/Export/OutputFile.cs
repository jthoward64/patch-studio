// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Export;

/// <summary>A file an export would write.</summary>
/// <param name="path">Its path in the data folder.</param>
/// <param name="size">Its length in bytes.</param>
/// <param name="read">Reads <see cref="Text"/>.</param>
public sealed class OutputFile(string path, long size, Func<string?> read)
{
    private readonly Lazy<string?> _text = new(read);

    public string Path => path;

    public long Size => size;

    /// <summary>The contents, or the first part of a long file, for a text file, read when first asked for; null for a plugin or another binary file, or
    /// when it can no longer be read.</summary>
    public string? Text => _text.Value;
}
