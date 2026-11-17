// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;

namespace PatchStudio.Core.Modlists.Storage;

internal static class ModlistXml
{
    public static readonly XNamespace Namespace = "urn:patchstudio:modlists";

    public static readonly XName Modlist = Namespace + "modlist";

    public static readonly XName Discovered = Namespace + "discovered";

    private static readonly XName Exclude = Namespace + "exclude";

    public static XElement ToXml(Modlist modlist) => new(
        Modlist,
        new XAttribute("id", modlist.Id),
        new XAttribute("name", modlist.Name),
        modlist.Starred ? new XAttribute("starred", true) : null,
        ModlistSourceXml.ToXml(modlist.Source),
        modlist.ExcludedMods.Select(m => new XElement(Exclude, new XAttribute("mod", m))));

    /// <returns>Null when the element holds anything this version cannot read.</returns>
    public static Modlist? FromXml(XElement e) =>
        Guid.TryParse((string?)e.Attribute("id"), out var id)
        && (string?)e.Attribute("name") is { } name
        && e.Elements().FirstOrDefault() is { } first
        && ModlistSourceXml.FromXml(first) is { } source
            ? new Modlist(id, name, source, [.. e.Elements(Exclude).Select(x => (string?)x.Attribute("mod")).OfType<string>()], (bool?)e.Attribute("starred") ?? false)
            : null;

    /// <param name="id">A starred discovered modlist.</param>
    public static XElement StarredToXml(Guid id) => new(Discovered, new XAttribute("id", id), new XAttribute("starred", true));

    /// <returns>The starred discovered modlist's id; null when the element holds anything this version cannot read.</returns>
    public static Guid? StarredFromXml(XElement e) =>
        Guid.TryParse((string?)e.Attribute("id"), out var id) && (bool?)e.Attribute("starred") == true ? id : null;
}
