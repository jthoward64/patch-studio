// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Health;

/// <summary>Where one health check stands: its last result and what it read for it.</summary>
/// <param name="Check">The check.</param>
/// <param name="Result">Its last result, or why it failed; null when it has not run.</param>
/// <param name="Inputs">What it read for <paramref name="Result"/>; null when it has not run.</param>
public sealed record CheckState(SessionCheck Check, Result<HealthResult>? Result = null, CheckInputs? Inputs = null)
{
    /// <summary>Its last result's findings; none when it failed or has not run.</summary>
    public IReadOnlyList<Finding> Findings => Result is not null && Result.TryGet(out var result, out _) ? result.Findings : [];

    /// <summary>The worst level of its findings the user has not acknowledged; worth a look when it failed, and ok before it has run.</summary>
    public HealthLevel Level(Acknowledged acknowledged)
    {
        ArgumentNullException.ThrowIfNull(acknowledged);
        return Result is { Problem: not null } ? HealthLevel.Warning
            : Findings.Where(f => !acknowledged.Covers(Check.Name, f)).Select(f => f.Level).DefaultIfEmpty(HealthLevel.Ok).Max();
    }

    /// <summary>Whether something it read changed since it ran, so its result may be out of date.</summary>
    public bool Outdated(ModlistContext modlist, IProjectView? project, IMachine machine) => Inputs?.Changed(modlist, project, machine) ?? false;

    /// <summary>Runs the check over the modlist as installed and the open project.</summary>
    /// <param name="modlist">The modlist as installed.</param>
    /// <param name="project">The open project, if any.</param>
    /// <param name="machine">The computer.</param>
    /// <param name="thorough">Whether the user asked for its fuller run.</param>
    internal CheckState Run(ModlistContext modlist, IProjectView? project, IMachine machine, bool thorough)
    {
        if (Check.Broken is { } broken)
        {
            return this with { Result = broken };
        }
        var read = new InputRecorder(modlist);
        var asked = project is null ? null : new ProjectViewRecorder(project);
        var computer = new MachineRecorder(machine);
        var result = Untrusted.Run(() => Check.Check!.Run(new HealthAsk(read, computer, asked, thorough)));
        return this with { Result = result, Inputs = CheckInputs.Of(modlist, read, asked, computer) };
    }
}
