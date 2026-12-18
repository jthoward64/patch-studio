// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Contract;
using PatchStudio.Contract.Projects;

namespace PatchStudio.Core.Health;

/// <summary>The open project one health check is asked through, keeping what it read.</summary>
/// <param name="project">The project as it stands.</param>
internal sealed class ProjectViewRecorder(IProjectView project) : IProjectView
{
    private readonly ConcurrentDictionary<string, Staleness> _staleness = new(StringComparer.Ordinal);
    private IReadOnlyList<ProjectLayer>? _layers;
    private IReadOnlyList<Problem>? _problems;

    public IReadOnlyList<ProjectLayer> Layers => _layers ??= project.Layers;

    public IReadOnlyList<Problem> Problems => _problems ??= project.Problems;

    public ProjectReads Read => new(_layers, _problems, new Dictionary<string, Staleness>(_staleness, StringComparer.Ordinal));

    public Staleness StalenessOf(string layer) => _staleness.GetOrAdd(layer, project.StalenessOf);
}
