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
        Set("terrain", settings.Terrain, Start.Terrain),
        Set("objects", settings.Objects, Start.Objects),
        Set("generated", settings.Generated, Start.Generated),
        Set("detail", settings.Detail, Start.Detail),
        Set("textureSize", settings.TextureSize, Start.TextureSize),
        Set("grass", settings.Grass, Start.Grass),
        Set("grassSpacing", settings.GrassSpacing, Start.GrassSpacing),
        Set("grassFullness", settings.GrassFullness, Start.GrassFullness),
        Set("grassHeight", settings.GrassHeight, Start.GrassHeight),
        Set("grassCarpet", settings.GrassCarpet, Start.GrassCarpet),
        Set("grassDebris", settings.GrassDebris, Start.GrassDebris),
        Set("save", settings.Save, Start.Save),
        Set("settlements", settings.Settlements, Start.Settlements),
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

    private static XAttribute? Set<T>(string name, T value, T start) => Equals(value, start) ? null : new XAttribute(name, value!);
}
