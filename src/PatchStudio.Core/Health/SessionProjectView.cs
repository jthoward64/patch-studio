// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Health;

/// <summary>An open project as health checks read it, as it stands when read.</summary>
/// <param name="session">The project's session.</param>
public sealed class SessionProjectView(ProjectSession session) : IProjectView
{
    public IReadOnlyList<ProjectLayer> Layers
    {
        get
        {
            var (project, order) = (session.Project, session.LayerOrder);
            var enabled = project.Enabled(order).Select(l => l.Id).ToHashSet(StringComparer.Ordinal);
            return [.. project.InGameOrder(order).Select(l => new ProjectLayer(l.Id, l.Name, l.Target, enabled.Contains(l.Id), MadeBy(l), l.Tool, l.Lod is { } lod ? session.LodAsRun(lod) : null))];
        }
    }

    public IReadOnlyList<ProjectProblem> Problems => ProjectProblems.Of(session);

    public Staleness StalenessOf(string layer) => session.StalenessOf(layer);

    private GeneratorKind? MadeBy(RulesLayer layer) =>
        layer.Tool is not null ? GeneratorKind.Tool : layer.Run is { } run ? session.GeneratorOf(run).Kind : null;
}
