// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

internal static class MeshPatchingXml
{
    public const string Element = "pgPatcher";

    public static XElement ToXml(MeshPatching patching) => new(
        Name(Element),
        patching.Options.OrderBy(o => o.Key).Select(o => new XElement(Name("option"), new XAttribute("name", o.Key), new XAttribute("on", o.Value))),
        Meshes("only", patching.Only),
        Meshes("never", patching.Never),
        patching.Mods.Select(e => new XElement(
            Name("mod"), new XAttribute("name", e.Mod), new XAttribute("place", e.Place), e.Other is { } other ? new XAttribute("other", other) : null)));

    /// <returns>The settings; any the schema would not take are left out.</returns>
    public static MeshPatching FromXml(XElement element) => new()
    {
        Options = element.Elements(Name("option")).Select(o => (Known: Enum.TryParse<MeshOption>((string?)o.Attribute("name"), out var option), Option: option, On: (bool?)o.Attribute("on") ?? false))
            .Where(o => o.Known).DistinctBy(o => o.Option).ToDictionary(o => o.Option, o => o.On),
        Only = Meshes(element.Element(Name("only"))),
        Never = Meshes(element.Element(Name("never"))),
        Mods = [.. element.Elements(Name("mod")).Select(Placed).OfType<PlacedMod>().DistinctBy(e => e.Mod, StringComparer.OrdinalIgnoreCase)],
    };

    private static XElement? Meshes(string name, IReadOnlyList<string>? meshes) =>
        meshes is null ? null : new XElement(Name(name), meshes.Select(m => new XElement(Name("mesh"), new XAttribute("path", m))));

    private static List<string>? Meshes(XElement? element) => element?.Elements(Name("mesh")).Select(m => (string?)m.Attribute("path")).OfType<string>().ToList();

    private static PlacedMod? Placed(XElement element)
    {
        var other = (string?)element.Attribute("other");
        return (string?)element.Attribute("name") is { } mod && Enum.TryParse<ModPlace>((string?)element.Attribute("place"), out var place) && (place is ModPlace.Ignored ? other is null : other is not null)
            ? new(mod, place, other)
            : null;
    }
}
