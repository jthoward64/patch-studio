// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;

namespace PatchStudio.DynDolod;

/// <summary>How a DynDOLOD layer's files in the exported mod stand.</summary>
/// <param name="Built">What the mod has of its run; null for nothing.</param>
/// <param name="Settings">Whether the layer asks for something else since.</param>
/// <param name="Changed">Whether something distant detail is made from changed.</param>
public sealed record LodStatus(WholeBuild? Built, bool Settings, bool Changed)
{
    /// <summary>The setting of a run that keeps what it read.</summary>
    internal const string Read = "read";

    /// <summary>The setting of a run that keeps what it was asked for.</summary>
    internal const string Asked = "asked";

    /// <param name="session">The project.</param>
    /// <param name="layer">A DynDOLOD layer of it.</param>
    public static LodStatus Of(ProjectSession session, RulesLayer layer)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(layer);
        if (WholeBuild.Of(session, layer) is not { } built)
        {
            return new(null, false, false);
        }
        var run = layer.Run!.Settings;
        return new(
            built, (run.GetValueOrDefault(Asked) as string) != PrintOf(layer.Lod ?? LodSettings.Default), (run.GetValueOrDefault(Read) as string) != LodInputs.Print(session, layer.Id));
    }

    /// <summary>Another for other settings.</summary>
    internal static string PrintOf(LodSettings settings) => LodSettingsXml.PrintOf(settings);
}
