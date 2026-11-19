// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml;
using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Fis;

/// <summary>FallUI's XML files, read from the data folder.</summary>
internal static class FisXml
{
    /// <param name="modlist">Holds the file.</param>
    /// <param name="path">Relative to the data folder.</param>
    /// <returns>The root element; null when the file is missing.</returns>
    /// <exception cref="XmlException">The file is not XML.</exception>
    public static XElement? Load(IModlistContext modlist, string path)
    {
        using var stream = modlist.OpenFile(path);
        return stream is null ? null : XDocument.Load(stream).Root;
    }

    /// <param name="modlist">Holds the file.</param>
    /// <param name="path">Relative to the data folder.</param>
    /// <param name="log">Where a file that is not XML is logged.</param>
    /// <returns>The root element; null when the file is missing or not XML.</returns>
    public static XElement? Read(IModlistContext modlist, string path, ILogger log)
    {
        try
        {
            return Load(modlist, path);
        }
        catch (XmlException e)
        {
            log.NotXml(path, e);
            return null;
        }
    }

    /// <summary>A comma-separated attribute as FallUI splits it: untrimmed, empty when the attribute is.</summary>
    public static IReadOnlyList<string> List(string? value) => string.IsNullOrEmpty(value) ? [] : value.Split(',');

    /// <summary>The loose <c>*.xml</c> files directly in an addon folder, in the order NTFS lists them to F4SE.</summary>
    /// <param name="modlist">Holds the folder.</param>
    /// <param name="folder">Relative to <c>Interface/</c>.</param>
    public static IEnumerable<string> Addons(IModlistContext modlist, string folder)
    {
        var directory = "Interface/" + folder.Replace('\\', '/').Trim('/');
        return modlist.FilesUnder(directory)
            .Where(p => p.Length > directory.Length + 1
                && p.IndexOf('/', directory.Length + 1, StringComparison.Ordinal) < 0
                && p.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)
                && modlist.IsLoose(p))
            .OrderBy(p => p[(directory.Length + 1)..], StringComparer.OrdinalIgnoreCase);
    }
}
