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
        choices.Custom is not null ? new XAttribute("custom", true) : null,
        Morphs(choices.Morphs),
        Preset(choices.Preset),
        choices.Groups.Order(StringComparer.Ordinal).Select(g => new XElement(Name("group"), new XAttribute("name", g))),
        choices.Bodies.Order().Select(b => new XElement(Name("body"), new XAttribute("type", b))),
        InOrder(choices.Outfits).Select(o => Outfit("outfit", o)),
        choices.Custom is { } custom ? InOrder(custom.Keys).Select(o => Settings(o, custom[o])) : null);

    /// <returns>The choices; any the schema would not take are left out.</returns>
    public static OutfitChoices FromXml(XElement element) => new()
    {
        Morphs = Morphs(element),
        Preset = Preset(element),
        Groups = element.Elements(Name("group")).Select(g => (string?)g.Attribute("name")).OfType<string>().ToHashSet(StringComparer.Ordinal),
        Bodies = element.Elements(Name("body")).Select(b => Enum.TryParse<BodyType>((string?)b.Attribute("type"), out var body) && Enum.IsDefined(body) ? body : (BodyType?)null).OfType<BodyType>().ToHashSet(),
        Outfits = element.Elements(Name("outfit")).Select(Id).OfType<OutfitId>().ToHashSet(),
        Custom = (bool?)element.Attribute("custom") == true
            ? element.Elements(Name("settings")).Where(s => Id(s) is not null).DistinctBy(Id).ToDictionary(s => Id(s)!, Settings)
            : null,
    };

    private static XElement Settings(OutfitId outfit, OutfitSettings settings) => Outfit(
        "settings", outfit, Morphs(settings.Morphs), Preset(settings.Preset),
        settings.Sliders.OrderBy(s => s.Key, StringComparer.Ordinal).Select(s =>
            new XElement(Name("slider"), new XAttribute("name", s.Key), End("small", s.Value.Small), End("big", s.Value.Big))),
        settings.Zaps.OrderBy(z => z.Key, StringComparer.Ordinal).Select(z => new XElement(Name("zap"), new XAttribute("name", z.Key), new XAttribute("on", z.Value))));

    private static OutfitSettings Settings(XElement element) => new()
    {
        Morphs = Morphs(element),
        Preset = Preset(element),
        Sliders = Named(element, "slider", s => new SliderValue((float?)s.Attribute("small"), (float?)s.Attribute("big"))),
        Zaps = Named(element, "zap", z => (bool?)z.Attribute("on") ?? false),
    };

    private static Dictionary<string, T> Named<T>(XElement element, string name, Func<XElement, T> value) =>
        element.Elements(Name(name)).Where(e => e.Attribute("name") is not null).DistinctBy(e => (string)e.Attribute("name")!).ToDictionary(e => (string)e.Attribute("name")!, value, StringComparer.Ordinal);

    private static XAttribute? End(string name, float? value) => value is { } set ? new XAttribute(name, set) : null;

    private static XAttribute? Morphs(bool built) => built ? new XAttribute("morphs", true) : null;

    private static bool Morphs(XElement element) => (bool?)element.Attribute("morphs") ?? false;

    private static XElement? Preset(PresetId? preset) =>
        preset is null ? null : new XElement(Name("preset"), new XAttribute("file", preset.File), new XAttribute("name", preset.Name));

    private static PresetId? Preset(XElement element) =>
        element.Element(Name("preset")) is { } preset && Named(preset) is ({ } file, { } name) ? new PresetId(file, name) : null;

    private static XElement Outfit(string element, OutfitId outfit, params object?[] content) =>
        new(Name(element), new XAttribute("file", outfit.File), new XAttribute("name", outfit.Name), content);

    private static IOrderedEnumerable<OutfitId> InOrder(IEnumerable<OutfitId> outfits) =>
        outfits.OrderBy(o => o.File, StringComparer.OrdinalIgnoreCase).ThenBy(o => o.Name, StringComparer.OrdinalIgnoreCase);

    private static OutfitId? Id(XElement element) => Named(element) is ({ } file, { } name) ? new(file, name) : null;

    private static (string? File, string? Name) Named(XElement element) => ((string?)element.Attribute("file"), (string?)element.Attribute("name"));
}
