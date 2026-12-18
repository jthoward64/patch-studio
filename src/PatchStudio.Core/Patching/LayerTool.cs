// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A program's version and earlier outputs, each worked out by a function.</summary>
/// <param name="version">The version it would run at now; null when that cannot be told.</param>
/// <param name="supersedes">Its earlier outputs in the modlist; none when null.</param>
public sealed class LayerTool(Func<LayerRun, string?> version, Func<LayerRun, GameData, IReadOnlyList<LayerRun>, IReadOnlyList<Superseded>>? supersedes = null) : ILayerTool
{
    public string? Version(LayerRun run) => version(run);

    public IReadOnlyList<Superseded> Supersedes(LayerRun run, GameData data, IReadOnlyList<LayerRun> runs) => supersedes?.Invoke(run, data, runs) ?? [];
}
