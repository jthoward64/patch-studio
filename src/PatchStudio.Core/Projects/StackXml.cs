// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

internal static class StackXml
{
    public static XElement ToXml(IReadOnlyList<StackItem> stack) => new(Name("stack"), Items(stack));

    /// <summary>The items, lowest first; one this version does not know is skipped.</summary>
    public static IReadOnlyList<StackItem> FromXml(XElement element) =>
    [
        .. element.Elements().Select(e => e.Name.LocalName switch
        {
            "layer" when (string?)e.Attribute("id") is { } id => new LayerItem(id, (bool?)e.Attribute("enabled") ?? true),
            "folder" when (string?)e.Attribute("id") is { } id && (string?)e.Attribute("name") is { } name => new FolderItem(id, name, FromXml(e)),
            _ => (StackItem?)null,
        }).OfType<StackItem>(),
    ];

    private static IEnumerable<XElement> Items(IEnumerable<StackItem> items) => items.Select(item => item switch
    {
        LayerItem layer => new XElement(Name("layer"), new XAttribute("id", layer.Layer), layer.Enabled ? null : new XAttribute("enabled", false)),
        FolderItem folder => new XElement(Name("folder"), new XAttribute("id", folder.Id), new XAttribute("name", folder.Name), Items(folder.Items)),
        _ => throw new ArgumentException($"No XML for {item}", nameof(items)),
    });
}
