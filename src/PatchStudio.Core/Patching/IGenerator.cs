// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>What makes one kind of generated layer, found by its run's <see cref="LayerRun.Generator"/>.</summary>
public interface IGenerator
{
    GeneratorKind Kind { get; }

    /// <summary>Whether its layer can be run again.</summary>
    bool Reruns { get; }

    /// <summary>The version it would run at now; null when it is gone.</summary>
    string? Version(LayerRun run);

    /// <summary>What the modlist still has active that the layer stands in for, so the game applies it as well; its <see cref="Superseded.Mod"/>
    /// unset.</summary>
    /// <param name="run">The layer's run.</param>
    /// <param name="read">The modlist as the frameworks read it.</param>
    /// <param name="data">The modlist's data, the project's own export left out.</param>
    /// <param name="runs">The runs of every layer the project has switched on.</param>
    IReadOnlyList<Superseded> StillActive(LayerRun run, IModlistContext read, GameData data, IReadOnlyList<LayerRun> runs);
}
