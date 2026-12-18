// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.ViewModels.Tools;

/// <summary>Builds the layers of one kind: runs what makes them again into them.</summary>
internal interface ILayerBuilder
{
    /// <summary>Whether Build All and Rebuild First build its layers; false for a program the user drives.</summary>
    bool Unattended { get; }

    /// <summary>Whether it builds the layer.</summary>
    bool Builds(RulesLayer layer);

    /// <summary>Builds the layer.</summary>
    /// <param name="layer">The layer.</param>
    /// <param name="batch">Stops the run it is part of; none for a layer built alone.</param>
    Task BuildAsync(RulesLayer layer, CancellationToken batch);
}
