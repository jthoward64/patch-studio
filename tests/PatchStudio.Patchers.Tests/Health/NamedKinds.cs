// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Health;

internal static class NamedKinds
{
    /// <summary>Runs a check, which must name the kind of each finding unless all its findings are ever of one.</summary>
    public static HealthResult RunNamed(this IHealthCheck check, HealthAsk ask)
    {
        var result = check.Run(ask);
        string[] codes = [.. result.Findings.Select(f => f.Code).Distinct()];
        if (check.Info.Kinds is { } kinds)
        {
            codes.ShouldBeSubsetOf(kinds.Keys);
            kinds.Values.ShouldBeUnique();
        }
        else
        {
            codes.Length.ShouldBeLessThanOrEqualTo(1);
        }
        return result;
    }
}
