// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Grass wants a grass cache in the modlist or a layer below.</summary>
internal sealed class GrassCheck : ILodCheck
{
    public string Option => "DoGrass";

    public SwitchHint Of(ProjectSession session, string? layer) => GrassCacheFound.Of(session, layer) switch
    {
        { Found: true } => new(true, Strings.LodGrassFound),
        { Above: { } above } => new(false, Formats.Format(Formats.LodGrassAbove, above)),
        _ => new(false, Strings.LodGrassNone),
    };
}
