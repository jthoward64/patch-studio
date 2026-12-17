// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.BodySlide;

/// <summary>What BodySlide's log says of a build.</summary>
/// <param name="Started">How many outfits it started on.</param>
/// <param name="Failed">The outfits it could not build by name, with why; it tells once it is through with all, then waits on a dialog.</param>
/// <param name="Done">Whether it built every outfit.</param>
/// <param name="Crash">What stopped it; null when nothing did.</param>
internal sealed partial record BuildLog(int Started, IReadOnlyDictionary<string, string> Failed, bool Done, string? Crash)
{
    public static BuildLog Read(string path)
    {
        var lines = new List<string>();
        if (File.Exists(path))
        {
            using var text = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
            while (text.ReadLine() is { } line)
            {
                lines.Add(line);
            }
        }
        return new(
            lines.Count(l => l.Contains(": Processing '", StringComparison.Ordinal)),
            lines.Select(l => Failure().Match(l)).Where(m => m.Success).DistinctBy(m => m.Groups[1].Value).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value.Trim()),
            lines.Exists(l => l.Contains("All command-line build sets processed successfully!", StringComparison.Ordinal)),
            lines.Find(l => l.Contains("the program will terminate", StringComparison.Ordinal)));
    }

    [GeneratedRegex("Failed to build '(.*?)': (.*)$")]
    private static partial Regex Failure();
}
