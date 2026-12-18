// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Tools;

/// <summary>Asks, before a run, about the layers below it that need building: true to build them first, false to run anyway, null to not run.</summary>
/// <param name="Layers">Them, the lowest first.</param>
internal sealed record BuildBelow(IReadOnlyList<LayerNeed> Layers)
{
    /// <summary>Each of them as it is listed.</summary>
    public IReadOnlyList<string> Lines => [.. Layers.Select(l => Formats.Format(l.Unattended ? Formats.BuildBelowLine : Formats.BuildBelowProgram, l.Name, l.Why))];
}
