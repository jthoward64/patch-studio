// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>Rule lines a runtime layer does not reproduce, counted by reason with a few examples each.</summary>
public sealed class ProblemLog
{
    private const int Examples = 20;

    private readonly OrderedDictionary<UnreadReason, Noted> _reasons = [];

    /// <summary>The lines by reason, in the order each reason was first met.</summary>
    public IReadOnlyList<UnreadLines> Lines =>
        [.. _reasons.Select(r => new UnreadLines(
            r.Key.Kind, Strings.FormatProblemLogLine(r.Key.Text, r.Value.Count, string.Join("; ", r.Value.Examples)), [.. r.Value.Files.Order(StringComparer.Ordinal)]))];

    /// <param name="reason">Why the line is not reproduced.</param>
    /// <param name="source">Where the line is, such as <c>file:line</c>.</param>
    public void Add(UnreadReason reason, string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!_reasons.TryGetValue(reason, out var noted))
        {
            _reasons[reason] = noted = new Noted();
        }
        noted.Count++;
        if (noted.Examples.Count < Examples)
        {
            noted.Examples.Add(source);
        }
        var colon = source.AsSpan().LastIndexOf(':');
        noted.Files.Add(colon > 0 && int.TryParse(source.AsSpan(colon + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out _) ? source[..colon] : source);
    }

    private sealed class Noted
    {
        public int Count { get; set; }

        public List<string> Examples { get; } = [];

        public HashSet<string> Files { get; } = [with(StringComparer.OrdinalIgnoreCase)];
    }
}
