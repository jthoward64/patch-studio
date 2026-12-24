// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using System.Text.Unicode;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>The text of rule files whose frameworks keep the bytes as they are.</summary>
public static class RuleText
{
    /// <summary>A UTF-8 byte order mark as <see cref="Read"/> leaves it, wherever it is in the file.</summary>
    public const char Bom = '\uFEFF';

    /// <summary>The file as UTF-8, or byte by byte when it is not valid UTF-8.</summary>
    public static string Read(IModlistContext modlist, string path)
    {
        ArgumentNullException.ThrowIfNull(modlist);
        using var stream = modlist.OpenFile(path)!;
        using var read = new MemoryStream();
        stream.CopyTo(read);
        var bytes = read.ToArray();
        return Utf8.IsValid(bytes) ? Encoding.UTF8.GetString(bytes) : Encoding.Latin1.GetString(bytes).Replace("\u00EF\u00BB\u00BF", Bom.ToString(), StringComparison.Ordinal);
    }
}
