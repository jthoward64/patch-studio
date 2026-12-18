// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.DynDolod;

/// <summary>What TexGen, DynDOLOD or xLODGen wrote of a run; it does once it ends.</summary>
/// <param name="Finished">Whether it says it is done.</param>
/// <param name="Messages">Its errors and warnings, each once.</param>
/// <param name="Last">The last thing it said.</param>
/// <param name="Worlds">The worlds it made terrain for.</param>
internal sealed partial record LodLog(bool Finished, IReadOnlyList<string> Messages, string Last, IReadOnlyList<string> Worlds)
{
    private static readonly string[] Done = ["TexGen completed successfully", "DynDOLOD plugins generated successfully", "LOD generation done."];

    /// <param name="path">The log; nothing was said without one.</param>
    /// <param name="debug">The longer log, which says whether it is done when the other does not; null for none.</param>
    public static LodLog Read(string path, string? debug = null)
    {
        var (finished, last) = (false, "");
        var messages = new List<string>();
        var worlds = new List<string>();
        var told = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in File.Exists(path) ? File.ReadLines(path) : [])
        {
            var said = Time().Replace(line, "").Trim();
            if (said.Length == 0)
            {
                continue;
            }
            last = said;
            finished |= Done.Contains(said, StringComparer.Ordinal);
            if (World().Match(said) is { Success: true } world)
            {
                worlds.Add(world.Groups[1].Value);
            }
            if (Message().IsMatch(said) && told.Add(said))
            {
                messages.Add(said);
            }
        }
        return new(finished || (File.Exists(debug) && File.ReadLines(debug).Any(l => Done.Any(d => l.EndsWith(d, StringComparison.Ordinal)))), messages, last, worlds);
    }

    [GeneratedRegex(@"^\[[0-9:]+\]\s*")]
    private static partial Regex Time();

    [GeneratedRegex(@"^\[([^\]]+)\] Generating Terrain LOD$")]
    private static partial Regex World();

    [GeneratedRegex(@"^(<?(Error|Warning):|.*<(Error|Warning):)", RegexOptions.IgnoreCase)]
    private static partial Regex Message();
}
