// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.Archives;

/// <summary>How an archive's name ties it to a plugin: <c>Plugin.bsa</c>, or <c>Plugin - Suffix.bsa</c>.</summary>
internal static class ArchiveNames
{
    private const string Delimiter = " - ";

    /// <returns>The name before the last <c> - </c>, or the whole name.</returns>
    public static string Plugin(string archive) => Split(archive).Plugin;

    /// <returns>The part after the last <c> - </c>, or null.</returns>
    public static string? Suffix(string archive) => Split(archive).Suffix;

    private static (string Plugin, string? Suffix) Split(string archive)
    {
        var name = Path.GetFileNameWithoutExtension(archive);
        var delimiter = name.LastIndexOf(Delimiter, StringComparison.OrdinalIgnoreCase);
        return delimiter < 0 ? (name, null) : (name[..delimiter], name[(delimiter + Delimiter.Length)..]);
    }
}
