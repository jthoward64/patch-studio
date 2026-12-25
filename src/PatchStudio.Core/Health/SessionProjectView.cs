// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Frozen;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Health;

/// <summary>An open project as health checks read it, as it stands when read.</summary>
/// <param name="session">The project's session.</param>
/// <param name="builds">Why the program building a tool's layer would build it again, by layer ID; layers it leaves out need nothing built.</param>
public sealed class SessionProjectView(ProjectSession session, Func<IReadOnlyDictionary<string, IReadOnlyList<string>>>? builds = null) : IProjectView, IPoorFitInputs
{
    private static readonly FrozenSet<string> ArmorTypes = FrozenSet.Create(StringComparer.Ordinal, "Armor", "ArmorAddon");

    private readonly Lazy<IReadOnlyDictionary<string, IReadOnlyList<string>>> _builds = new(() => builds?.Invoke() ?? new Dictionary<string, IReadOnlyList<string>>());

    public IReadOnlyList<ProjectLayer> Layers
    {
        get
        {
            var (project, order) = (session.Project, session.LayerOrder);
            var enabled = project.Enabled(order).Select(l => l.Id).ToHashSet(StringComparer.Ordinal);
            return [.. project.InGameOrder(order).Select(l => new ProjectLayer(l.Id, l.Name, l.Target, enabled.Contains(l.Id), MadeBy(l), l.Tool, l.Settings is LodSettings lod ? session.LodAsRun(lod) : null))];
        }
    }

    public IReadOnlyList<ProjectProblem> Problems => ProjectProblems.Of(session);

    public Staleness StalenessOf(string layer) =>
        _builds.Value.GetValueOrDefault(layer) is { Count: > 0 } build ? session.StalenessOf(layer) with { Build = build } : session.StalenessOf(layer);

    public IReadOnlyList<PoorFitArmor>? PoorFit() => MeshShape.PoorFit.All(session);

    string IPoorFitInputs.PoorFitInputs => InputFingerprints.PluginsNow(session.Records.Data) + session.EditsPrint(ArmorTypes);

    private GeneratorKind? MadeBy(RulesLayer layer) =>
        layer.Tool is not null ? GeneratorKind.Tool : layer.Run is { } run ? session.GeneratorOf(run).Kind : null;
}
