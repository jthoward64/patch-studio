// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>Which mods' voice files a LipGenerator layer makes lip data for, in its file.</summary>
internal static class LipChoicesXml
{
    public const string Element = "lipGenerator";

    public static XElement ToXml(LipChoices choices) =>
        new(Name(Element), choices.Own ? new XAttribute("own", true) : null, choices.Mods.Order(StringComparer.OrdinalIgnoreCase).Select(m => new XElement(Name("mod"), new XAttribute("name", m))));

    public static LipChoices FromXml(XElement element) =>
        new() { Mods = element.Elements(Name("mod")).Select(m => (string?)m.Attribute("name")).OfType<string>().ToHashSet(), Own = (bool?)element.Attribute("own") ?? false };
}
