// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Health;

/// <summary>What is wrong with an open project as it stands, described as findings for health checks.</summary>
public static class ProjectProblems
{
    /// <summary>Patchers that did not open, rule lines not reproduced, plugins loading after the output, what the layers get wrong,
    /// what the replay could not do and Edits that may not show in game.</summary>
    public static IReadOnlyList<ProjectProblem> Of(ProjectSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return
        [
            .. session.Patchers.Failures.Select(f => Of(new PatcherNotOpened(f.Patcher.Name, f.Error), null)),
            .. session.BaselineProblems.Select(p => Of(p, null)),
            .. session.OutputProblems.Select(p => Of(p, null)),
            .. session.LayerProblems.Select(p => Of(p.Problem, p.Layer)),
            .. session.Replay.Problems.Select(p => Of(p, null)),
            .. session.PrecombinedEdits is { } hidden ? [Fixed(Of(hidden, null), PrevisFix(session))] : Array.Empty<ProjectProblem>(),
        ];
    }

    /// <summary>A problem as a finding: where it is, its level, its subjects and its fix.</summary>
    /// <param name="problem">The problem.</param>
    /// <param name="layer">The ID of the layer it is with; null when it is with none.</param>
    public static ProjectProblem Of(Problem problem, string? layer)
    {
        ArgumentNullException.ThrowIfNull(problem);
        Subject[] onLayer = layer is null ? [] : [new LayerSubject(layer)];
        var code = problem.GetType().Name;
        return problem switch
        {
            PatcherNotOpened => new(ProblemArea.Patchers, new(HealthLevel.Problem, code, problem, [])),
            FrameworkLinesUnread lines => new(ProblemArea.Frameworks, new(
                lines.Kind is UnreadKind.Unsupported or UnreadKind.Failing ? HealthLevel.Warning : HealthLevel.Info, $"{code}.{lines.Kind}", problem,
                [.. lines.Lines.Select(l => l.Path).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal).Select(f => new FileSubject(f))])),
            PluginsAfterProject after => new(ProblemArea.Output, new(HealthLevel.Problem, code, problem, [.. after.After.Select(p => new PluginSubject(p))])),
            LayerSupersedes supersedes => new(ProblemArea.Layers, new(
                HealthLevel.Problem, $"{code}.{supersedes.Items[0].Reason}", problem, [.. onLayer, .. supersedes.Items.SelectMany(SubjectsOf).Distinct()])),
            WriterFailed or LayerCannotExpress => new(ProblemArea.Layers, new(HealthLevel.Problem, code, problem, onLayer)),
            WrittenFilesDiffer differ => new(ProblemArea.Layers, new(HealthLevel.Warning, code, problem, [.. onLayer, .. differ.Files.Select(f => new FileSubject(f))])),
            CellsSkipped skipped => new(ProblemArea.Layers, new(HealthLevel.Warning, code, problem, [.. onLayer, .. skipped.Cells.Select(c => new RecordSubject(c, "Cell"))])),
            { Rule: { } rule } => new(ProblemArea.Rules, new(
                HealthLevel.Warning, code, problem, rule.Source is { } source ? [new FileSubject(source.Path)] : [], new RemoveRule(rule))),
            CannotCreate create => new(ProblemArea.Records, new(HealthLevel.Problem, code, problem, [new RecordSubject(create.Record, create.RecordType)])),
            PrecombinedEdits edits => new(ProblemArea.Records, new(
                HealthLevel.Warning, code, problem, [.. edits.References.Select(r => new RecordSubject(r, PlacedKinds.ObjectReference))])),
            TraitsFailed failed => new(ProblemArea.Records, new(HealthLevel.Problem, code, problem, [new RecordSubject(failed.Record, failed.RecordType)])),
            _ => new(layer is null ? ProblemArea.Records : ProblemArea.Layers, new(HealthLevel.Warning, code, problem, onLayer)),
        };
    }

    private static ProjectProblem Fixed(ProjectProblem problem, FindingAction fix) => problem with { Finding = problem.Finding with { Action = fix } };

    private static FindingAction PrevisFix(ProjectSession session) =>
        session.PrevisLayer is not { } layer ? new AddToolLayer(ToolKind.Previsibine)
        : session.StalenessOf(layer.Id).Stale ? new RerunLayer(layer.Id)
        : new OpenLayerSettings(layer.Id, "ProjectCells");

    // what is still active, and the mod installing it
    private static IEnumerable<Subject> SubjectsOf(Superseded item)
    {
        yield return item.Kind switch
        {
            SupersededKind.Mod => new ModSubject(item.Name),
            SupersededKind.Plugin when ModKey.TryFromFileName(item.Name, out var plugin) => new PluginSubject(plugin),
            SupersededKind.Plugin or SupersededKind.File => new FileSubject(item.Name),
            _ => throw new ArgumentOutOfRangeException(nameof(item), item.Kind, null),
        };
        if (item.Mod is { } mod)
        {
            yield return new ModSubject(mod);
        }
    }
}
