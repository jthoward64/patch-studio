// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;

namespace PatchStudio.Patchers.Health;

/// <summary>Archives in the data folder the game does not load: named after no active plugin and listed in no INI.</summary>
internal sealed class ArchivesCheck : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new("archives", Strings.CheckArchivesName, Strings.CheckArchivesDescription);

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        var archives = ask.Modlist.Archives;
        List<Finding> findings = [.. archives.Unloaded.Select(a => new Finding(HealthLevel.Warning, "NoPlugin", new PatcherText(Strings.FormatArchiveNotLoaded(a)), [new FileSubject(a)]))];
        return new HealthResult(findings.Count == 0 ? Strings.FormatCheckArchivesOk(archives.Loaded.Count) : Strings.FormatCheckArchivesFound(archives.Loaded.Count), findings);
    }
}
