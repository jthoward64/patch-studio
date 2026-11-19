// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>Rule lines a runtime layer cannot reproduce, counted by reason with a few examples each.</summary>
public sealed class ProblemLog
{
    private const int Examples = 20;

    private readonly Dictionary<string, (int Count, List<string> Examples)> _problems = [with(StringComparer.Ordinal)];
    private readonly HashSet<string> _files = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>The files of every line not reproduced, from sources given as <c>file:line</c>.</summary>
    public IReadOnlySet<string> Files => _files;

    public IReadOnlyList<string> Lines =>
        [.. _problems.Select(p => Strings.FormatProblemLogLine(p.Key, p.Value.Count, string.Join("; ", p.Value.Examples)))];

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
        _files.Add(source.AsSpan().LastIndexOf(':') is var colon and > 0 && int.TryParse(source.AsSpan(colon + 1), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out _) ? source[..colon] : source);
    }
}
