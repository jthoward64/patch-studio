// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>Rule lines a runtime layer cannot reproduce, counted by reason with a few examples each.</summary>
public sealed class ProblemLog
{
    private const int Examples = 20;

    private readonly Dictionary<string, (int Count, List<string> Examples)> _problems = [with(StringComparer.Ordinal)];

    public IReadOnlyList<string> Lines =>
        [.. _problems.Select(p => $"{p.Key}: {p.Value.Count} lines, such as {string.Join("; ", p.Value.Examples)}")];

    /// <param name="reason">Why the line is not reproduced.</param>
    /// <param name="source">Where the line is, such as <c>file:line</c>.</param>
    public void Add(string reason, string source)
    {
        var (count, examples) = _problems.GetValueOrDefault(reason, (0, []));
        if (examples.Count < Examples)
        {
            examples.Add(source);
        }
        _problems[reason] = (count + 1, examples);
    }
}
