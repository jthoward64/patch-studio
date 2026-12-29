// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>How an EasyLODF4 layer makes distant terrain, objects and grass, in its file: only what differs from how it starts.</summary>
internal static class EasyLodF4SettingsXml
{
    public const string Element = "easyLodF4";

    private static readonly EasyLodF4Settings Start = EasyLodF4Settings.Default;

    public static XElement ToXml(EasyLodF4Settings settings) => new(
        Name(Element),
        LodSettingsXml.Changed("terrain", settings.Terrain, Start.Terrain),
        LodSettingsXml.Changed("objects", settings.Objects, Start.Objects),
        LodSettingsXml.Changed("generated", settings.Generated, Start.Generated),
        LodSettingsXml.Changed("detail", settings.Detail, Start.Detail),
        LodSettingsXml.Changed("textureSize", settings.TextureSize, Start.TextureSize),
        LodSettingsXml.Changed("grass", settings.Grass, Start.Grass),
        LodSettingsXml.Changed("grassSpacing", settings.GrassSpacing, Start.GrassSpacing),
        LodSettingsXml.Changed("grassFullness", settings.GrassFullness, Start.GrassFullness),
        LodSettingsXml.Changed("grassHeight", settings.GrassHeight, Start.GrassHeight),
        LodSettingsXml.Changed("grassCarpet", settings.GrassCarpet, Start.GrassCarpet),
        LodSettingsXml.Changed("grassDebris", settings.GrassDebris, Start.GrassDebris),
        LodSettingsXml.Changed("save", settings.Save, Start.Save),
        LodSettingsXml.Changed("settlements", settings.Settlements, Start.Settlements),
        LodSettingsXml.Worlds(settings.Worlds));

    public static EasyLodF4Settings FromXml(XElement element) => new()
    {
        Worlds = LodSettingsXml.Worlds(element),
        Terrain = (bool?)element.Attribute("terrain") ?? Start.Terrain,
        Objects = (bool?)element.Attribute("objects") ?? Start.Objects,
        Generated = (bool?)element.Attribute("generated") ?? Start.Generated,
        Detail = Enum.TryParse<GeneratedDetail>((string?)element.Attribute("detail"), out var detail) ? detail : Start.Detail,
        TextureSize = (int?)element.Attribute("textureSize") ?? Start.TextureSize,
        Grass = (bool?)element.Attribute("grass") ?? Start.Grass,
        GrassSpacing = (int?)element.Attribute("grassSpacing") ?? Start.GrassSpacing,
        GrassFullness = (double?)element.Attribute("grassFullness") ?? Start.GrassFullness,
        GrassHeight = (double?)element.Attribute("grassHeight") ?? Start.GrassHeight,
        GrassCarpet = (bool?)element.Attribute("grassCarpet") ?? Start.GrassCarpet,
        GrassDebris = (bool?)element.Attribute("grassDebris") ?? Start.GrassDebris,
        Save = (string?)element.Attribute("save"),
        Settlements = (bool?)element.Attribute("settlements") ?? Start.Settlements,
    };
}
