// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;

namespace PatchStudio.Tests.Support.Fakes;

/// <summary>A health check that answers as told and counts its runs.</summary>
public sealed class FakeCheck(string name, bool live, Func<HealthAsk, HealthResult> run, IReadOnlyDictionary<string, string>? kinds = null) : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new(name, name, Kinds: kinds);

    public bool Live => live;

    public int Runs { get; private set; }

    public HealthResult Run(HealthAsk ask)
    {
        Runs++;
        return run(ask);
    }
}
