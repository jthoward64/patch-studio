// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>What the host knows of a program that makes generated layers.</summary>
public interface ILayerTool
{
    /// <summary>The version it would run at now; null leaves the run at its own.</summary>
    string? Version(LayerRun run);

    /// <summary>What the modlist still has active of the program's own earlier output, which a layer it made stands in for.</summary>
    /// <param name="run">The layer's run.</param>
    /// <param name="data">The modlist's data, the project's own export left out.</param>
    /// <param name="runs">The runs of every layer the project has switched on.</param>
    IReadOnlyList<Superseded> Supersedes(LayerRun run, GameData data, IReadOnlyList<LayerRun> runs);
}
