// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Projects;

/// <summary>The settings a layer keeps beside its run, which another program or the build reads when the layer runs.</summary>
internal static class LayerSettings
{
    /// <summary>A fingerprint of the settings; null for a layer with none.</summary>
    public static string? Print(RulesLayer layer) => layer.Settings is { } settings ? InputFingerprints.Hash(LayerSettingsXml.ToXml(settings).ToString(SaveOptions.DisableFormatting)) : null;

    /// <summary>The run, recording the settings the layer has as it is stored.</summary>
    public static LayerRun Stamped(RulesLayer layer, LayerRun run) => run with { Inputs = run.Inputs with { Settings = Print(layer) } };
}
