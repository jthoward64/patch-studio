// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>The list of a layer's files in its content file.</summary>
internal static class LayerFilesXml
{
    public static XElement ToXml(string name, LayerFiles files) =>
        new(Name(name), files.List.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => new XElement(
            Name("file"),
            new XAttribute("path", f.Key),
            new XAttribute("size", f.Value.Size),
            new XAttribute("written", f.Value.Written.ToString("O", CultureInfo.InvariantCulture)),
            new XAttribute("sha256", f.Value.Sha256))));

    /// <param name="name">What the list is named.</param>
    /// <param name="content">The content file.</param>
    /// <param name="folder">Where the files are.</param>
    public static LayerFiles FromXml(string name, XElement? content, string folder)
    {
        var list = new Dictionary<string, LayerFile>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in content?.Element(Name(name))?.Elements(Name("file")) ?? [])
        {
            if ((string?)file.Attribute("path") is { } path && Export.MemoryFiles.Inside(path)
                && long.TryParse((string?)file.Attribute("size"), NumberStyles.None, CultureInfo.InvariantCulture, out var size)
                && DateTime.TryParse((string?)file.Attribute("written"), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var written)
                && (string?)file.Attribute("sha256") is { } hash)
            {
                list[path] = new LayerFile(size, written, hash);
            }
        }
        return list.Count == 0 ? LayerFiles.None : new LayerFiles(list, LayerFolder.At(folder));
    }
}
