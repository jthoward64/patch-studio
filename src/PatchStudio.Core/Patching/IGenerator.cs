// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>What makes one kind of generated layer, found by its run's <see cref="LayerRun.Generator"/>.</summary>
public interface IGenerator
{
    GeneratorKind Kind { get; }

    /// <summary>Whether its layer can be run again.</summary>
    bool Reruns { get; }

    /// <summary>Whether its layer can run again on the changed records alone.</summary>
    bool RerunsChanged { get; }

    /// <summary>The version it would run at now; null when it is gone.</summary>
    string? Version(LayerRun run);

    /// <summary>What the run took in that the game still applies itself, so it applies twice.</summary>
    /// <param name="run">The layer's run.</param>
    /// <param name="read">The modlist as the frameworks read it.</param>
    IReadOnlyList<string> StillActive(LayerRun run, IModlistContext read);
}
