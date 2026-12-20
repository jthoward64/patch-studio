// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.Archives;

/// <summary>How an archive's name ties it to a plugin: <c>Plugin.bsa</c>, or <c>Plugin - Suffix.bsa</c>.</summary>
internal static class ArchiveNames
{
    private const string Delimiter = " - ";

    /// <returns>The plugin names the archive can belong to: its whole name, then the name before the last <c> - </c>.</returns>
    public static IEnumerable<string> Plugins(string archive)
    {
        var name = Path.GetFileNameWithoutExtension(archive);
        yield return name;
        var delimiter = name.LastIndexOf(Delimiter, StringComparison.OrdinalIgnoreCase);
        if (delimiter >= 0)
        {
            yield return name[..delimiter];
        }
    }

    /// <returns>The part after the plugin's name and <c> - </c>, or null when the archive is named after the plugin alone.</returns>
    public static string? Suffix(string archive, string plugin)
    {
        var name = Path.GetFileNameWithoutExtension(archive);
        return name.Length > plugin.Length + Delimiter.Length ? name[(plugin.Length + Delimiter.Length)..] : null;
    }
}
