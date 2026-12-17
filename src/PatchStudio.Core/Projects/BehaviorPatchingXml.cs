// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>Which patches a Pandora layer applies, in its file.</summary>
internal static class BehaviorPatchingXml
{
    public const string Element = "pandora";

    public static XElement ToXml(BehaviorPatching patching) => new(
        Name(Element),
        patching.Off.Order(StringComparer.OrdinalIgnoreCase).Select(Patch("off")),
        patching.Order is { } order ? new XElement(Name("order"), order.Select(Patch("patch"))) : null);

    public static BehaviorPatching FromXml(XElement element) => new()
    {
        Off = Codes(element.Elements(Name("off"))),
        Order = element.Element(Name("order")) is { } order ? Codes(order.Elements(Name("patch"))) : null,
    };

    private static Func<string, XElement> Patch(string name) => code => new XElement(Name(name), new XAttribute("code", code));

    private static List<string> Codes(IEnumerable<XElement> patches) =>
        [.. patches.Select(p => (string?)p.Attribute("code")).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)];
}
