// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;

namespace PatchStudio.Tests.Support.Fakes;

/// <summary>An open project of the given layers, each fresh unless given otherwise, with no problems.</summary>
/// <param name="layers">Its layers; none when null.</param>
/// <param name="staleness">How stale some of its layers are, by ID.</param>
/// <param name="poorFit">The armors poor fit finds; null for mesh shape not measured.</param>
public sealed class FakeProject(
    IReadOnlyList<ProjectLayer>? layers = null, IReadOnlyDictionary<string, Staleness>? staleness = null, IReadOnlyList<PoorFitArmor>? poorFit = null) : IProjectView
{
    public IReadOnlyList<ProjectLayer> Layers => layers ?? [];

    public IReadOnlyList<ProjectProblem> Problems { get; init; } = [];

    public Staleness StalenessOf(string layer) => staleness?.GetValueOrDefault(layer, Staleness.Fresh) ?? Staleness.Fresh;

    public IReadOnlyList<PoorFitArmor>? PoorFit() => poorFit;
}
