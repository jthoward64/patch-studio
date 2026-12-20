// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;

namespace PatchStudio.Patchers.Health;

/// <summary>Plugins winning leveled lists, containers or NPC inventories that two or more plugins override, without what the others add or take out,
/// while the project has no Merged Lists layer.</summary>
internal sealed class MergedListsCheck : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new("merges", Strings.CheckMergesName, Strings.CheckMergesDescription);

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        if (ask.Project?.Layers.Any(l => l.Enabled && l.Made == GeneratorKind.MergedLists) is true)
        {
            return HealthResult.Ok(Strings.CheckMergesLayered);
        }
        List<Finding> findings =
        [
            .. ask.Modlist.MergedLists().GroupBy(m => m.Winner).Select(g => new Finding(
                HealthLevel.Warning, "ListsUnmerged", new PatcherText(Strings.FormatListsUnmerged(g.Key.FileName.String, g.Count())),
                [new PluginSubject(g.Key), .. g.Select(m => new RecordSubject(m.Record, m.RecordType))], new AddMergedListsLayer())),
        ];
        return findings.Count == 0 ? HealthResult.Ok(Strings.CheckMergesOk) : new HealthResult(Strings.CheckMergesFound, findings);
    }
}
