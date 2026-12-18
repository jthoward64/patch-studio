// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.DynDolod;

/// <summary>Groups a run's messages by kind, each with DynDOLOD's page for it.</summary>
public static partial class LodMessageGroups
{
    /// <summary>Errors first, then warnings, the largest groups first in each.</summary>
    public static IReadOnlyList<LodMessageGroup> Of(IEnumerable<string> lines) =>
    [
        .. lines.Select(Read)
            .GroupBy(m => (m.Kind, m.Words, m.Page))
            .Select(g => new LodMessageGroup(g.Key.Kind, g.Key.Words, g.Any(m => m.IsError), g.Key.Page, [.. g.Select(m => m.Line)]))
            .OrderByDescending(g => g.IsError).ThenByDescending(g => g.Lines.Count).ThenBy(g => g.Words, StringComparer.Ordinal),
    ];

    private static (LodMessageKind? Kind, string Words, bool IsError, Uri? Page, string Line) Read(string line)
    {
        if (Said().Match(line) is not { Success: true } said)
        {
            return (null, line, false, null, line);
        }
        var (body, isError) = (said.Groups[2].Value.TrimEnd('>', ' '), said.Groups[1].Value.Equals("Error", StringComparison.OrdinalIgnoreCase));
        if (LodMessageKinds.Of(body) is { } known)
        {
            return (known.Kind, known.Title, isError, known.Page, line);
        }
        var words = string.Join(' ', body.Split(' ').TakeWhile(w => w.Length > 0 && w.All(char.IsLetter)));
        return (null, words.Length > 0 ? words : body, isError, LodMessageKinds.Index, line);
    }

    // a message can be wrapped in another of the same severity
    [GeneratedRegex(@"(Error|Warning):\s*(?:<(?:Error|Warning):\s*)*(.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex Said();
}
