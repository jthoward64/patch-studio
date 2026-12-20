// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Records.Merges;

/// <summary>The merges a Merged Lists layer gives, built again whole from the load order.</summary>
public sealed class MergedListsGenerator : IGenerator
{
    public static MergedListsGenerator Instance { get; } = new();

    public const string Id = "merged-lists";

    /// <summary>Changes when the same load order would be merged otherwise.</summary>
    public const string Version = "1";

    public GeneratorKind Kind => GeneratorKind.MergedLists;

    public bool Reruns => true;

    string? IGenerator.Version(LayerRun run) => Version;

    public IReadOnlyList<Superseded> StillActive(LayerRun run, IModlistContext read, GameData data, IReadOnlyList<LayerRun> runs) => [];
}
