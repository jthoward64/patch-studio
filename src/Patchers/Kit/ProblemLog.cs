// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>Rule lines a runtime layer does not reproduce, by reason.</summary>
public sealed class ProblemLog
{
    private readonly OrderedDictionary<UnreadReason, List<RuleSource>> _reasons = [];

    /// <summary>The lines by reason, in the order each reason was first met.</summary>
    public IReadOnlyList<UnreadLines> Lines => [.. _reasons.Select(r => new UnreadLines(r.Key.Kind, r.Key.Text, [.. r.Value.Distinct().OrderBy(l => l.Path, StringComparer.Ordinal).ThenBy(l => l.Line)]))];

    /// <param name="reason">Why the line is not reproduced.</param>
    /// <param name="source">The line.</param>
    public void Add(UnreadReason reason, RuleSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!_reasons.TryGetValue(reason, out var lines))
        {
            _reasons[reason] = lines = [];
        }
        lines.Add(source);
    }
}
