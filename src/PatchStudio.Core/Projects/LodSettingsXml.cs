// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>How a DynDOLOD layer makes distant detail, in its file.</summary>
internal static class LodSettingsXml
{
    public const string Element = "dynDolod";

    public static XElement ToXml(LodSettings settings) => new(
        Name(Element),
        settings.Quality is { } quality ? new XAttribute("quality", quality) : null,
        Worlds(settings.Worlds),
        Options("option", settings.Options),
        Options("texGen", settings.TexGen),
        settings.Rules is { } rules ? new XElement(Name("rules"), rules.Select(r => new XElement(Name("rule"), r))) : null);

    public static LodSettings FromXml(XElement element) => new()
    {
        Quality = (string?)element.Attribute("quality"),
        Worlds = Worlds(element),
        Options = Options(element, "option"),
        TexGen = Options(element, "texGen"),
        Rules = element.Element(Name("rules")) is { } rules ? [.. rules.Elements(Name("rule")).Select(r => r.Value)] : null,
    };

    /// <summary>Another for other settings.</summary>
    public static string PrintOf(LodSettings settings) => PrintOf(ToXml(settings));

    internal static string PrintOf(XElement settings) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(settings.ToString(SaveOptions.DisableFormatting))))[..16];

    internal static XElement? Worlds(IReadOnlyList<string>? worlds) =>
        worlds is null ? null : new(Name("worlds"), worlds.Order(StringComparer.OrdinalIgnoreCase).Select(w => new XElement(Name("world"), new XAttribute("name", w))));

    internal static IReadOnlyList<string>? Worlds(XElement element) =>
        element.Element(Name("worlds")) is { } worlds ? [.. worlds.Elements(Name("world")).Select(w => (string?)w.Attribute("name")).OfType<string>()] : null;

    internal static IEnumerable<XElement> Options(string name, IReadOnlyDictionary<string, string> options) =>
        options.OrderBy(o => o.Key, StringComparer.Ordinal).Select(o => new XElement(Name(name), new XAttribute("name", o.Key), new XAttribute("value", o.Value)));

    internal static Dictionary<string, string> Options(XElement element, string name)
    {
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var option in element.Elements(Name(name)))
        {
            if ((option.Attribute("name")?.Value, option.Attribute("value")?.Value) is ({ } key, { } value))
            {
                options[key] = value;
            }
        }
        return options;
    }
}
