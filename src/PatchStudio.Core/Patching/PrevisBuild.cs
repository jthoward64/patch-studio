// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>What the project's previs layer built, as it stands.</summary>
/// <param name="Cells">The cells whose precombined meshes it built.</param>
/// <param name="Layers">The IDs of the layers whose Edits it built them with.</param>
internal sealed record PrevisBuild(IReadOnlySet<FormKey> Cells, IReadOnlySet<string> Layers)
{
    /// <summary>The field dating a cell's precombined meshes, which a previs layer carries for no cell whose previs alone it built.</summary>
    public const string MeshesDate = "PreCombinedFilesTimestamp";

    private static readonly ConditionalWeakTable<RulesLayer, IReadOnlySet<FormKey>> Read = [];

    /// <param name="layer">The previs layer.</param>
    /// <param name="layers">The IDs of the layers whose Edits it read.</param>
    public static PrevisBuild Of(RulesLayer layer, IReadOnlySet<string> layers) => new(Read.GetValue(layer, CellsOf), layers);

    private static HashSet<FormKey> CellsOf(RulesLayer layer) =>
        [.. layer.Rules.Where(r => r.Changes.Any(c => c is CarryField { Field: MeshesDate })).SelectMany(r => FormSets.Of(r.Filter) ?? [])];
}
