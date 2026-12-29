// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Frozen;
using System.Xml.Linq;
using PatchStudio.Contract.Projects;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>A layer's settings, in its file: one element, named for their kind.</summary>
internal static class LayerSettingsXml
{
    private static readonly Kind[] Kinds =
    [
        Of(OutfitChoicesXml.Element, OutfitChoicesXml.ToXml, OutfitChoicesXml.FromXml),
        Of(NpcFaceChoicesXml.Element, NpcFaceChoicesXml.ToXml, NpcFaceChoicesXml.FromXml),
        Of(MeshPatchingXml.Element, MeshPatchingXml.ToXml, MeshPatchingXml.FromXml),
        Of(BehaviorPatchingXml.Element, BehaviorPatchingXml.ToXml, BehaviorPatchingXml.FromXml),
        Of(LodSettingsXml.Element, LodSettingsXml.ToXml, LodSettingsXml.FromXml),
        Of(TerrainSettingsXml.Element, TerrainSettingsXml.ToXml, TerrainSettingsXml.FromXml),
        Of(GrassSettingsXml.Element, GrassSettingsXml.ToXml, GrassSettingsXml.FromXml),
        Of(EasyLodF4SettingsXml.Element, EasyLodF4SettingsXml.ToXml, EasyLodF4SettingsXml.FromXml),
        Of(LodliteSettingsXml.Element, LodliteSettingsXml.ToXml, LodliteSettingsXml.FromXml),
        Of(LipChoicesXml.Element, LipChoicesXml.ToXml, LipChoicesXml.FromXml),
        Of(VoiceChoicesXml.Element, VoiceChoicesXml.ToXml, VoiceChoicesXml.FromXml),
        Of(DerivedSettingsXml.Element, DerivedSettingsXml.ToXml, DerivedSettingsXml.FromXml),
    ];

    private static readonly FrozenDictionary<Type, Kind> ByType = Kinds.ToFrozenDictionary(k => k.Type);

    private static readonly FrozenDictionary<XName, Kind> ByName = Kinds.ToFrozenDictionary(k => k.Name);

    public static XElement ToXml(ILayerSettings settings) => ByType[settings.GetType()].ToXml(settings);

    /// <param name="layer">The layer's element.</param>
    /// <returns>Null for a layer without settings, or with some that do not read.</returns>
    public static ILayerSettings? FromXml(XElement layer) =>
        layer.Elements().Select(e => ByName.GetValueOrDefault(e.Name)?.FromXml(e)).OfType<ILayerSettings>().FirstOrDefault();

    private static Kind Of<T>(string element, Func<T, XElement> toXml, Func<XElement, T?> fromXml)
        where T : class, ILayerSettings => new(typeof(T), Name(element), s => toXml((T)s), fromXml);

    private sealed record Kind(Type Type, XName Name, Func<ILayerSettings, XElement> ToXml, Func<XElement, ILayerSettings?> FromXml);
}
