// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Health;

/// <summary>Where every health check the patchers offer stands.</summary>
/// <param name="Checks">Each check, in the patchers' order.</param>
public sealed record HealthState(IReadOnlyList<CheckState> Checks)
{
    /// <summary>The patchers' checks, none run yet; a broken one stands as failed.</summary>
    public static HealthState Of(PatcherSessions patchers) =>
        new([.. (patchers ?? throw new ArgumentNullException(nameof(patchers))).Sessions.SelectMany(s => SessionCheck.Of(s.Patcher, s.Session))
            .Select(c => new CheckState(c, c.Broken is { } broken ? Result.Err<HealthResult>(broken) : null))]);

    /// <summary>The worst level of any check that raises an alert, leaving out what the user acknowledged; ok when only information is open.</summary>
    public HealthLevel Worst(Acknowledged acknowledged) => Checks.Select(c => c.Level(acknowledged)).Where(l => l.Alerts()).DefaultIfEmpty(HealthLevel.Ok).Max();

    /// <summary>Whether it is worse than it was: from ok to worth a look, or to wrong.</summary>
    public bool WorseThan(HealthState before, Acknowledged acknowledged) => Worst(acknowledged) > (before ?? throw new ArgumentNullException(nameof(before))).Worst(acknowledged);

    /// <summary>Runs each live check that has not run or whose reads changed; the others stay as they are.</summary>
    /// <param name="modlist">The modlist as installed.</param>
    /// <param name="project">The open project.</param>
    /// <param name="machine">The computer.</param>
    /// <param name="cancel">Stops before the checks not yet begun.</param>
    public HealthState Refresh(ModlistContext modlist, IProjectView project, IMachine machine, CancellationToken cancel = default) =>
        new([.. Checks.AsParallel().AsOrdered().WithCancellation(cancel).Select(c => c.Check.Live && (c.Inputs is null || c.Inputs.Changed(modlist, project, machine)) ? c.Run(modlist, project, machine, thorough: false) : c)]);

    /// <summary>Runs one check, live or not, as the user asks.</summary>
    /// <param name="check">Its qualified name.</param>
    /// <param name="thorough">Whether the user asked for its fuller run.</param>
    /// <param name="modlist">The modlist as installed.</param>
    /// <param name="project">The open project.</param>
    /// <param name="machine">The computer.</param>
    public HealthState Run(string check, bool thorough, ModlistContext modlist, IProjectView project, IMachine machine) =>
        new([.. Checks.Select(c => c.Check.Name == check ? c.Run(modlist, project, machine, thorough) : c)]);
}
