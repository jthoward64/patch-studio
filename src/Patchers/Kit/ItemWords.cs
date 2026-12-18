// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace PatchStudio.Patchers.Kit;

/// <summary>How the item model reads an editor ID or path into words, and the keys that find an item's series.</summary>
public static partial class ItemWords
{
    /// <summary>The words of an editor ID or path, split at case changes and digits, separated by spaces.</summary>
    /// <param name="text">The text.</param>
    public static string Of(string? text) => string.Join(' ', Word().Matches(text ?? "").Select(m => m.Value));

    /// <summary>
    /// The keys an item shares with others of its plugin in a series: its name's first word, its name's first two words,
    /// its mesh, and its editor ID with a trailing number cut and, past six letters, three more; an empty key finds none.
    /// </summary>
    /// <param name="name">The item's name.</param>
    /// <param name="mesh">Its mesh path.</param>
    /// <param name="editorId">Its editor ID.</param>
    [SuppressMessage("Globalization", "CA1308", Justification = "the keys are compared lower case, as the trainer made them")]
    public static IReadOnlyList<string> SeriesKeys(string? name, string? mesh, string? editorId)
    {
        var stem = Stem().Replace((name ?? "").ToLowerInvariant(), " ").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var id = Trailing().Replace(editorId ?? "", "");
        return [stem.FirstOrDefault() ?? "", string.Join(' ', stem.Take(2)), (mesh ?? "").ToLowerInvariant(), id.Length > 6 ? id[..^3] : id];
    }

    [GeneratedRegex(@"[A-Z]+(?![a-z])|[A-Z]?[a-z]+|\d+")]
    private static partial Regex Word();

    [GeneratedRegex(@"[\d_#:().-]+")]
    private static partial Regex Stem();

    [GeneratedRegex(@"[\d_]+$")]
    private static partial Regex Trailing();
}
