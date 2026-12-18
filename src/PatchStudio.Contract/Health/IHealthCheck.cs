// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Health;

/// <summary>Looks over the modlist, and the open project when there is one, for what is fine, worth a look or wrong.</summary>
public interface IHealthCheck
{
    /// <summary>Identity and description.</summary>
    HealthCheckInfo Info { get; }

    /// <summary>Whether it is cheap enough to run when the modlist opens and whenever what it read changes; otherwise it runs when the user asks.</summary>
    bool Live { get; }

    /// <summary>Runs the check.</summary>
    /// <param name="ask">What it looks at; what it reads through it is its input, so the host runs it again when that changes.</param>
    HealthResult Run(HealthAsk ask);
}
