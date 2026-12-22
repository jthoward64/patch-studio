// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Health;

/// <summary>Output a program run outside PatchStudio left in an enabled mod, made before what it reads changed, for programs the project has no layer of.</summary>
internal sealed class OutsideRunsCheck : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new("outside", Strings.CheckOutsideName, Strings.CheckOutsideDescription, Kinds: new Dictionary<string, string>
    {
        ["OutsideAdded"] = Strings.KindOutsideAdded,
        ["OutsideGone"] = Strings.KindOutsideGone,
    });

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        var layered = ask.Project.Layers.Select(l => l.Tool).OfType<ToolKind>().ToHashSet();
        List<Finding> findings = [.. ask.Modlist.OutsideRuns.Where(r => !layered.Contains(r.Tool)).SelectMany(Of)];
        return findings.Count == 0 ? HealthResult.Ok(Strings.CheckOutsideOk) : new HealthResult(Strings.CheckOutsideFound, findings);
    }

    private static IEnumerable<Finding> Of(OutsideRun run)
    {
        var ran = run.RanWith.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var installed = run.Installed.Select(i => i.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        List<RunInput> added = [.. run.Installed.Where(i => !ran.Contains(i.Code))];
        List<string> gone = [.. run.RanWith.Where(c => !installed.Contains(c))];
        var tool = Name(run.Tool);
        if (added.Count > 0)
        {
            yield return new(HealthLevel.Warning, "OutsideAdded", new PatcherText(Strings.FormatOutsideAdded(tool, run.Mod, Punctuation.List([.. added.Select(i => i.Name)]))),
                [new ModSubject(run.Mod), .. added.Select(i => i.Mod).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).Select(m => new ModSubject(m))],
                new AddToolLayer(run.Tool));
        }
        if (gone.Count > 0)
        {
            yield return new(HealthLevel.Warning, "OutsideGone", new PatcherText(Strings.FormatOutsideGone(tool, run.Mod, Punctuation.List(gone))),
                [new ModSubject(run.Mod)], new AddToolLayer(run.Tool));
        }
    }

    private static string Name(ToolKind tool) => tool switch
    {
        ToolKind.Pandora => "Pandora",
        _ => tool.ToString(),
    };
}
