// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;

namespace PatchStudio.PgPatcher;

/// <summary>What PGPatcher tells of a run in its log and, as its log lacks why it gave up until someone closes its dialog, in what it prints.</summary>
/// <param name="Finished">Whether it ran to the end.</param>
/// <param name="Critical">Why it gave up; null when it did not.</param>
/// <param name="Errors">What it could not do, each once, and went on.</param>
/// <param name="Share">How much of the step it is at is done, from 0 to 1; null when it does not say.</param>
internal sealed partial record PgLog(bool Finished, string? Critical, IReadOnlyList<string> Errors, double? Share)
{
    /// <param name="folder">The folder of its logs, the older parts of one beside it.</param>
    /// <param name="printed">The end of what it printed.</param>
    public static PgLog Read(string folder, string printed)
    {
        var (finished, critical, errors, share) = (false, (string?)null, new List<string>(), (double?)null);
        foreach (var line in printed.Split('\n'))
        {
            if (Line().Match(line.TrimEnd()) is { Success: true } said && said.Groups[1].Value == "critical")
            {
                critical ??= said.Groups[2].Value;
            }
        }
        // the parts are numbered from the newest, which has none
        foreach (var file in (Directory.Exists(folder) ? Directory.GetFiles(folder, "PGPatcher*.log") : []).OrderByDescending(f => f.Length).ThenByDescending(f => f, StringComparer.Ordinal))
        {
            using var reader = new StreamReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
            while (reader.ReadLine() is { } line)
            {
                if (Progress().Match(line) is { Success: true } at)
                {
                    share = double.Parse(at.Groups[1].ValueSpan, CultureInfo.InvariantCulture) / 100;
                }
                else if (Line().Match(line) is { Success: true } said)
                {
                    var text = said.Groups[2].Value;
                    switch (said.Groups[1].Value)
                    {
                        case "critical":
                            critical ??= text;
                            break;
                        case "error":
                            errors.Add(text);
                            break;
                        default:
                            finished |= text.StartsWith("PGPatcher took", StringComparison.Ordinal);
                            share = text.Contains("Summary:", StringComparison.Ordinal) ? null : share;
                            break;
                    }
                }
            }
        }
        return new(finished, critical, [.. errors.Distinct(StringComparer.Ordinal)], share);
    }

    [GeneratedRegex(@"Progress: \d+/\d+ \[(\d+)%\]")]
    private static partial Regex Progress();

    [GeneratedRegex(@"\[[^\]]*\] \[(\w+)\] (.*)$")]
    private static partial Regex Line();
}
