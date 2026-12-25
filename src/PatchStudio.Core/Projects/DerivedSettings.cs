// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;

namespace PatchStudio.Core.Projects;

/// <summary>What a derived layer works out.</summary>
/// <param name="Kind">Which derived layer it is.</param>
public sealed record DerivedSettings(DerivedLayer Kind) : ILayerSettings
{
    /// <summary>Which fields a Restored Fields layer gives back, as changes from the default.</summary>
    public FieldPicks Picks { get; init; } = FieldPicks.Default;

    ToolKind? ILayerSettings.Tool => null;

    FileBuild ILayerSettings.Built => FileBuild.None;
}
