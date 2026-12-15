// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://github.com/matortheeternal/TES5EditScripts abe8a57fd6f73c9ad4e1f734800f0b519f176fd3: Edit Scripts/AT - Re-Balancer v1.0.pas
// Ported from https://github.com/matortheeternal/TES5EditScripts abe8a57fd6f73c9ad4e1f734800f0b519f176fd3: Edit Scripts/AT - Re-Evaluator v1.0.pas

namespace PatchStudio.Patchers.Kit;

/// <summary>A rule table read in order as matortheeternal's scripts read theirs: a row that applies with else on skips the rows after it up to
/// and including the first with else off.</summary>
public static class ElseRows
{
    /// <summary>How many rows applied.</summary>
    /// <param name="rows">The rows, in order.</param>
    /// <param name="orElse">Whether a row has else on.</param>
    /// <param name="applies">Applies a row not skipped, in order, saying whether it did.</param>
    public static int Apply<T>(IEnumerable<T> rows, Func<T, bool> orElse, Func<T, bool> applies)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(orElse);
        ArgumentNullException.ThrowIfNull(applies);
        var (applied, skipping) = (0, false);
        foreach (var row in rows)
        {
            if (skipping)
            {
                skipping = orElse(row);
                continue;
            }
            if (applies(row))
            {
                applied++;
                skipping = orElse(row);
            }
        }
        return applied;
    }
}
