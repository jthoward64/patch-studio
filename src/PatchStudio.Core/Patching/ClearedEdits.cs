// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>What clearing the project's edits to some records does: the records taken out of its hand-made layers' rules, and the generated
/// layers left editing them.</summary>
/// <param name="Taken">The actions taking the records out of a hand-made layer's rules, for each layer with any.</param>
/// <param name="Kept">The generated layers whose rules still name the records; they change only by running again.</param>
public sealed record ClearedEdits(IReadOnlyList<(string Layer, IReadOnlyList<ProjectAction> Actions)> Taken, IReadOnlyList<RulesLayer> Kept)
{
    /// <summary>The project with the records taken out of its hand-made layers' rules.</summary>
    public Project Apply(Project project) => Taken.Aggregate(project, (edited, taken) => LayerEdits.Apply(edited, taken.Layer, taken.Actions));
}
