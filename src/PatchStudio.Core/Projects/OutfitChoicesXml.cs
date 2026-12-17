// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

internal static class OutfitChoicesXml
{
    public const string Element = "bodySlide";

    public static XElement ToXml(OutfitChoices choices) => new(
        Name(Element),
        choices.Morphs ? new XAttribute("morphs", true) : null,
        choices.Preset is { } preset ? new XElement(Name("preset"), new XAttribute("file", preset.File), new XAttribute("name", preset.Name)) : null,
        choices.Groups.Order(StringComparer.Ordinal).Select(g => new XElement(Name("group"), new XAttribute("name", g))),
        InOrder(choices.Outfits).Select(o => Outfit("outfit", o)),
        InOrder(choices.Zaps.Keys).Where(o => choices.Zaps[o].Count > 0).Select(o => Outfit(
            "zaps", o, choices.Zaps[o].OrderBy(z => z.Key, StringComparer.Ordinal).Select(z => new XElement(Name("zap"), new XAttribute("name", z.Key), new XAttribute("on", z.Value))))));

    /// <returns>The choices; any the schema would not take are left out.</returns>
    public static OutfitChoices FromXml(XElement element) => new()
    {
        Morphs = (bool?)element.Attribute("morphs") ?? false,
        Preset = element.Element(Name("preset")) is { } preset && Named(preset) is ({ } file, { } name) ? new PresetId(file, name) : null,
        Groups = element.Elements(Name("group")).Select(g => (string?)g.Attribute("name")).OfType<string>().ToHashSet(StringComparer.Ordinal),
        Outfits = element.Elements(Name("outfit")).Select(Id).OfType<OutfitId>().ToHashSet(),
        Zaps = element.Elements(Name("zaps")).Where(z => Id(z) is not null).DistinctBy(Id).ToDictionary(
            z => Id(z)!,
            z => (IReadOnlyDictionary<string, bool>)z.Elements(Name("zap")).Where(e => e.Attribute("name") is not null).DistinctBy(e => (string)e.Attribute("name")!)
                .ToDictionary(e => (string)e.Attribute("name")!, e => (bool?)e.Attribute("on") ?? false, StringComparer.Ordinal)),
    };

    private static XElement Outfit(string element, OutfitId outfit, params object[] content) =>
        new(Name(element), new XAttribute("file", outfit.File), new XAttribute("name", outfit.Name), content);

    private static IOrderedEnumerable<OutfitId> InOrder(IEnumerable<OutfitId> outfits) =>
        outfits.OrderBy(o => o.File, StringComparer.OrdinalIgnoreCase).ThenBy(o => o.Name, StringComparer.OrdinalIgnoreCase);

    private static OutfitId? Id(XElement element) => Named(element) is ({ } file, { } name) ? new(file, name) : null;

    private static (string? File, string? Name) Named(XElement element) => ((string?)element.Attribute("file"), (string?)element.Attribute("name"));
}
