// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.Patchers.Fis;

/// <summary>An item name split as FallUI's <c>findMatchIcon</c> splits it: up to two leading tags and what follows.</summary>
/// <param name="First">The first tag's keyword, if the name starts with one FallUI knows.</param>
/// <param name="Second">A second tag's keyword, read only when the first hides and one follows it.</param>
/// <param name="Rest">The name after the tags read.</param>
internal sealed record FisName(string? First, string? Second, string Rest)
{
    public static FisName Parse(string name, Regex pattern, FisTags tags)
    {
        if (Take(name, pattern, tags) is not var (first, afterFirst))
        {
            return new FisName(null, null, name);
        }
        if (tags.Get(first)!.HideTag && afterFirst is ['[', ..] && Take(afterFirst, pattern, tags) is var (second, afterSecond))
        {
            return new FisName(first, second, afterSecond);
        }
        return new FisName(first, null, afterFirst);
    }

    private static (string Keyword, string After)? Take(string name, Regex pattern, FisTags tags) =>
        pattern.Match(name) is { Success: true } match && tags.Get(match.Groups[1].Value) is not null
            ? (match.Groups[1].Value, name[(match.Index + match.Length)..])
            : null;
}
