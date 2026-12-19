// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;

namespace PatchStudio.Patchers.Health;

/// <summary>Whether Microsoft Defender scans the files the folder helper opens, which it already scanned as a tool opened them in the folder.</summary>
internal sealed class DefenderCheck : IHealthCheck
{
    public const string ScansHelper = "scans-helper";

    private static readonly CompositeFormat ScansHelperProblem = CompositeFormat.Parse(Strings.DefenderScansHelperProblem);

    public HealthCheckInfo Info { get; } = new("defender", Strings.DefenderName, Strings.DefenderDescription);

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        var machine = ask.Machine;
        if (!machine.DefenderScans)
        {
            return HealthResult.Ok(Strings.DefenderOff);
        }
        if (machine.FolderHelperExcluded)
        {
            return HealthResult.Ok(Strings.DefenderExcluded);
        }
        var problem = new PatcherText(string.Format(CultureInfo.CurrentCulture, ScansHelperProblem, machine.FolderHelper));
        return new HealthResult(Strings.DefenderScansHelper, [new Finding(HealthLevel.Warning, ScansHelper, problem, [], new ExcludeFolderHelper())]);
    }
}
