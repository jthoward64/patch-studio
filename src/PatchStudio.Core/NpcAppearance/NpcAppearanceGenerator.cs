// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>The faces an NPC Appearance layer's choices come to, built again whole.</summary>
public sealed class NpcAppearanceGenerator : IGenerator
{
    public static NpcAppearanceGenerator Instance { get; } = new();

    public const string Id = "npc-appearance";

    /// <summary>Changes when the same choices would be built otherwise.</summary>
    public const string Version = "1";

    public GeneratorKind Kind => GeneratorKind.NpcAppearance;

    public bool Reruns => true;

    string? IGenerator.Version(LayerRun run) => Version;

    public IReadOnlyList<Superseded> StillActive(LayerRun run, IModlistContext read, GameData data, IReadOnlyList<LayerRun> runs) => [];
}
