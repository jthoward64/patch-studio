// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;

namespace PatchStudio.Patchers.Health;

/// <summary>Rules installed for a runtime framework that is not, and a framework installed with nothing for it.</summary>
internal sealed class InstalledFrameworksCheck : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new("installed", Strings.CheckInstalledName, Strings.CheckInstalledDescription, Kinds: new Dictionary<string, string>
    {
        ["RulesWithoutFramework"] = Strings.KindRulesWithoutFramework,
        ["FrameworkUnused"] = Strings.KindFrameworkUnused,
    });

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        List<Finding> findings = [];
        foreach (var framework in ask.Modlist.RuntimeFrameworks)
        {
            var installed = ask.Modlist.FileExists(framework.Dll);
            if (framework.Rules > 0 && !installed)
            {
                findings.Add(new(HealthLevel.Warning, "RulesWithoutFramework",
                    new PatcherText(Strings.FormatFrameworkMissing(framework.Name, framework.Rules, framework.Dll)), [.. framework.RuleFiles.Select(f => new FileSubject(f))]));
            }
            else if (framework.Rules == 0 && installed)
            {
                findings.Add(new(HealthLevel.Warning, "FrameworkUnused", new PatcherText(Strings.FormatFrameworkUnused(framework.Name, framework.Dll)), [new FileSubject(framework.Dll)]));
            }
        }
        return new HealthResult(findings.Count == 0 ? Strings.CheckInstalledOk : Strings.CheckInstalledFound, findings);
    }
}
