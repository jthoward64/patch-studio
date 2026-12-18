// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Health;

/// <summary>A health check a patcher offers, read once as its session opened.</summary>
/// <param name="Patcher">The patcher offering it.</param>
/// <param name="Check">The check; null when the patcher's checks could not be read.</param>
/// <param name="Info">Its identity and description.</param>
/// <param name="Live">Whether it runs on its own when what it read changes.</param>
/// <param name="Broken">Why it cannot run; null when it can.</param>
public sealed record SessionCheck(PatcherManifest Patcher, IHealthCheck? Check, HealthCheckInfo Info, bool Live, Problem? Broken = null)
{
    /// <summary>Its qualified name, <c>patcherId:name</c>.</summary>
    public string Name => QualifiedNames.Of(Patcher.Id, Info.Name);

    /// <summary>The checks a patcher's session offers; one broken check standing for them all when they cannot be read.</summary>
    public static IReadOnlyList<SessionCheck> Of(PatcherManifest patcher, IPatcherSession session) =>
        Untrusted.Run(() => session.HealthChecks.ToList()).TryGet(out var checks, out var failed)
            ? [.. checks.Select(c => Of(patcher, c))]
            : [new(patcher, null, new HealthCheckInfo("", patcher.Name), Live: false, failed)];

    private static SessionCheck Of(PatcherManifest patcher, IHealthCheck check) =>
        Untrusted.Run(() => (check.Info, check.Live)).TryGet(out var read, out var failed)
            ? new(patcher, check, read.Info, read.Live)
            : new(patcher, check, new HealthCheckInfo(check.GetType().Name, check.GetType().Name), Live: false, failed);
}
