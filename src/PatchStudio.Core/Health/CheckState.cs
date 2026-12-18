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
    /// <summary>Its result's level; worth a look when it failed, and ok before it has run.</summary>
    public HealthLevel Level => Result is null ? HealthLevel.Ok : Result.TryGet(out var result, out _) ? result.Level : HealthLevel.Warning;

    /// <summary>Whether something it read changed since it ran, so its result may be out of date.</summary>
    public bool Outdated(ModlistContext modlist, IProjectView? project) => Inputs?.Changed(modlist, project) ?? false;

    /// <summary>Runs the check over the modlist as installed and the open project.</summary>
    internal CheckState Run(ModlistContext modlist, IProjectView? project)
    {
        if (Check.Broken is { } broken)
        {
            return this with { Result = broken };
        }
        var read = new InputRecorder(modlist);
        var asked = project is null ? null : new ProjectViewRecorder(project);
        var result = Untrusted.Run(() => Check.Check!.Run(new HealthAsk(read, asked)));
        return this with { Result = result, Inputs = CheckInputs.Of(modlist, read, asked) };
    }
}
