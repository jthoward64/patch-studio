// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>How an xLODGen layer makes distant terrain, in its file.</summary>
internal static class TerrainSettingsXml
{
    public const string Element = "xLodGen";

    public static XElement ToXml(TerrainSettings settings) => new(Name(Element), LodSettingsXml.Worlds(settings.Worlds), LodSettingsXml.Options("option", settings.Options));

    public static TerrainSettings FromXml(XElement element) => new() { Worlds = LodSettingsXml.Worlds(element), Options = LodSettingsXml.Options(element, "option") };

    /// <summary>Another for other settings.</summary>
    public static string PrintOf(TerrainSettings settings) => LodSettingsXml.PrintOf(ToXml(settings));
}
