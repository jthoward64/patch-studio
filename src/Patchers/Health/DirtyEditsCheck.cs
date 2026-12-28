// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;

namespace PatchStudio.Patchers.Health;

/// <summary>Plugins that delete records of their masters or carry them unchanged; reads every plugin's records, so it runs when asked.</summary>
internal sealed class DirtyEditsCheck : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new("dirty", Strings.CheckDirtyName, Strings.CheckDirtyDescription, Thorough: true, Kinds: new Dictionary<string, string>
    {
        ["DeletedNavmeshes"] = Strings.KindDeletedNavmeshes,
        ["DeletedRecords"] = Strings.KindDeletedRecords,
        ["SameAsOrigin"] = Strings.KindSameAsOrigin,
        ["SameAsMaster"] = Strings.KindSameAsMaster,
    });

    public bool Live => false;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        var navmeshes = ask.Modlist.DeletedNavmeshes();
        var told = navmeshes.Select(n => (n.Plugin, n.Navmesh)).ToHashSet();
        var deleted = ask.Modlist.DeletedRecords().Where(d => !told.Contains((d.Plugin, d.Record))).GroupBy(d => d.Plugin).Select(g => new Finding(
            HealthLevel.Warning, "DeletedRecords", new PatcherText(Strings.FormatDirtyDeleted(g.Key.FileName.String, g.Count())),
            [new PluginSubject(g.Key), .. g.Select(d => new RecordSubject(d.Record, d.RecordType))]));
        var identical = ask.Modlist.IdenticalRecords(ask.Thorough).GroupBy(i => i.Plugin).Select(g => new Finding(
            HealthLevel.Warning, ask.Thorough ? "SameAsMaster" : "SameAsOrigin",
            new PatcherText(ask.Thorough ? Strings.FormatDirtySameAsMaster(g.Key.FileName.String, g.Count()) : Strings.FormatDirtySameAsOrigin(g.Key.FileName.String, g.Count())),
            [new PluginSubject(g.Key), .. g.Select(i => new RecordSubject(i.Record, i.RecordType))]));
        List<Finding> findings = [.. navmeshes.GroupBy(n => n.Plugin).Select(g => Navmeshes(g.Key, [.. g])), .. deleted, .. identical];
        var text = Strings.FormatSentences(findings.Count == 0 ? Strings.CheckDirtyOk : Strings.CheckDirtyFound, ask.Thorough ? Strings.CheckDirtyByMaster : Strings.CheckDirtyByOrigin);
        return new HealthResult(text, findings);
    }

    private static Finding Navmeshes(ModKey plugin, IReadOnlyList<DeletedNavmesh> navmeshes)
    {
        List<RecordSubject> named = [.. navmeshes.SelectMany(n => n.NamedBy).Distinct()];
        var text = Strings.FormatDirtyNavmeshes(plugin.FileName.String, navmeshes.Count);
        return new(
            HealthLevel.Warning, "DeletedNavmeshes", new PatcherText(named.Count == 0 ? text : Strings.FormatSentences(text, Strings.FormatDirtyNavmeshesNamed(named.Count))),
            [new PluginSubject(plugin), .. navmeshes.Select(n => new RecordSubject(n.Navmesh, "NavigationMesh")), .. named]);
    }
}
