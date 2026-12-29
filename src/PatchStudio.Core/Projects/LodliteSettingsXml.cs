// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>How a lodlite layer makes distant terrain, objects and trees, in its file: only what differs from how it starts.</summary>
internal static class LodliteSettingsXml
{
    public const string Element = "lodlite";

    private static readonly LodliteSettings Start = LodliteSettings.Default;

    public static XElement ToXml(LodliteSettings settings) => new(
        Name(Element),
        LodSettingsXml.Changed("terrain", settings.Terrain, Start.Terrain),
        LodSettingsXml.Changed("vertexColors", settings.VertexColors, Start.VertexColors),
        LodSettingsXml.Changed("trees", settings.Trees, Start.Trees),
        LodSettingsXml.Changed("treeSize", settings.TreeSize, Start.TreeSize),
        LodSettingsXml.Changed("generated", settings.Generated, Start.Generated),
        LodSettingsXml.Changed("atlas", settings.Atlas, Start.Atlas),
        LodSettingsXml.Changed("stitched", settings.Stitched, Start.Stitched),
        LodSettingsXml.Changed("map", settings.Map, Start.Map),
        LodSettingsXml.Changed("seasons", settings.Seasons, Start.Seasons),
        LodSettingsXml.Changed("largeReferences", settings.LargeReferences, Start.LargeReferences),
        LodSettingsXml.Worlds(settings.Worlds));

    public static LodliteSettings FromXml(XElement element) => new()
    {
        Worlds = LodSettingsXml.Worlds(element),
        Terrain = (bool?)element.Attribute("terrain") ?? Start.Terrain,
        VertexColors = (bool?)element.Attribute("vertexColors") ?? Start.VertexColors,
        Trees = (bool?)element.Attribute("trees") ?? Start.Trees,
        TreeSize = (int?)element.Attribute("treeSize") ?? Start.TreeSize,
        Generated = (bool?)element.Attribute("generated") ?? Start.Generated,
        Atlas = (bool?)element.Attribute("atlas") ?? Start.Atlas,
        Stitched = (bool?)element.Attribute("stitched") ?? Start.Stitched,
        Map = (bool?)element.Attribute("map") ?? Start.Map,
        Seasons = (bool?)element.Attribute("seasons") ?? Start.Seasons,
        LargeReferences = (bool?)element.Attribute("largeReferences") ?? Start.LargeReferences,
    };
}
