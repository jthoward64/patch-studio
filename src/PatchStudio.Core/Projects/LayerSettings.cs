// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Projects;

/// <summary>The settings a layer keeps beside its run, which another program or the build reads when the layer runs.</summary>
internal static class LayerSettings
{
    /// <summary>The settings as the layer's file holds them.</summary>
    public static IEnumerable<XElement> Elements(RulesLayer layer) => new[]
    {
        layer.Patching is { } patching ? MeshPatchingXml.ToXml(patching) : null,
        layer.Behaviors is { } behaviors ? BehaviorPatchingXml.ToXml(behaviors) : null,
        layer.Lod is { } lod ? LodSettingsXml.ToXml(lod) : null,
        layer.Terrain is { } terrain ? TerrainSettingsXml.ToXml(terrain) : null,
        layer.Grass is { } grass ? GrassSettingsXml.ToXml(grass) : null,
        layer.Lips is { } lips ? LipChoicesXml.ToXml(lips) : null,
        layer.Voices is { } voices ? VoiceChoicesXml.ToXml(voices) : null,
        layer.Faces is { } faces ? NpcFaceChoicesXml.ToXml(faces) : null,
        layer.Derived is { } derived ? DerivedLayerXml.ToXml(derived, layer.Picks) : null,
    }.OfType<XElement>();

    /// <summary>A fingerprint of the settings; null for a layer with none.</summary>
    public static string? Print(RulesLayer layer) =>
        Elements(layer).Select(e => e.ToString(SaveOptions.DisableFormatting)).ToList() is { Count: > 0 } settings ? InputFingerprints.Hash(string.Join('\n', settings)) : null;

    /// <summary>The run, recording the settings the layer has as it is stored.</summary>
    public static LayerRun Stamped(RulesLayer layer, LayerRun run) => run with { Inputs = run.Inputs with { Settings = Print(layer) } };
}
