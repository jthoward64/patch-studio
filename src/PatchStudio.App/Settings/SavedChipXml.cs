// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.Settings;

/// <summary>Saved chips as <c>chip</c> elements, in the namespace of the file they are kept in.</summary>
internal static class SavedChipXml
{
    public static IReadOnlyList<SavedChip> Read(XElement parent) =>
    [
        .. parent.Elements(parent.Name.Namespace + "chip").Select(c => new SavedChip(
            (string)c.Attribute("kind")!,
            (bool)c.Attribute("negated")!,
            [.. c.Elements(c.Name.Namespace + "value").Select(v => new SavedValue((string)v.Attribute("key")!, (string)v.Attribute("name")!))],
            (bool?)c.Attribute("all") ?? false)),
    ];

    public static IEnumerable<XElement> Write(XNamespace ns, IReadOnlyList<SavedChip> chips) =>
        chips.Select(c => new XElement(
            ns + "chip",
            new XAttribute("kind", c.Kind),
            new XAttribute("negated", c.Negated),
            c.All ? new XAttribute("all", true) : null,
            c.Values.Select(v => new XElement(ns + "value", new XAttribute("key", v.Key), new XAttribute("name", v.Name)))));
}
