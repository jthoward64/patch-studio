// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>How a grass cache layer makes the cache, in its file.</summary>
internal static class GrassSettingsXml
{
    public const string Element = "fasterNgio";

    public static XElement ToXml(GrassSettings settings) => new(
        Name(Element),
        settings.AsInGame ? new XAttribute("asInGame", true) : null,
        settings.OnGraphicsCard ? new XAttribute("onGraphicsCard", true) : null,
        LodSettingsXml.Worlds(settings.Worlds));

    public static GrassSettings FromXml(XElement element) => new()
    {
        Worlds = LodSettingsXml.Worlds(element),
        AsInGame = (bool?)element.Attribute("asInGame") ?? false,
        OnGraphicsCard = (bool?)element.Attribute("onGraphicsCard") ?? false,
    };

    /// <summary>Another for other settings.</summary>
    public static string PrintOf(GrassSettings settings) => LodSettingsXml.PrintOf(ToXml(settings));
}
