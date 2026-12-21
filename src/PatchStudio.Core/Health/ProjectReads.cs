// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;

namespace PatchStudio.Core.Health;

/// <summary>What a health check read of the open project, as it read it.</summary>
/// <param name="Layers">The layers; null when not read.</param>
/// <param name="Problems">The project's problems; null when not read.</param>
/// <param name="Staleness">Each layer whose staleness was read, with it.</param>
/// <param name="PoorFit">The print of what poor fit was measured from, as <see cref="IPoorFitInputs"/> gives it; null when not read.</param>
public sealed record ProjectReads(IReadOnlyList<ProjectLayer>? Layers, IReadOnlyList<ProjectProblem>? Problems, IReadOnlyDictionary<string, Staleness> Staleness, string? PoorFit = null)
{
    /// <summary>Whether the project answers each read the same now.</summary>
    public bool SameIn(IProjectView project) =>
        (Layers is null || Layers.SequenceEqual(project.Layers))
        && (Problems is null || Problems.SequenceEqual(project.Problems))
        && Staleness.All(s => s.Value.Equals(project.StalenessOf(s.Key)))
        && (PoorFit is null || PoorFit == InputsOf(project));

    /// <summary>The print of what poor fit is measured from in a project; empty for one that cannot tell.</summary>
    internal static string InputsOf(IProjectView project) => (project as IPoorFitInputs)?.PoorFitInputs ?? "";
}
