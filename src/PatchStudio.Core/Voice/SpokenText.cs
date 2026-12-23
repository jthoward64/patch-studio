// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.Core.Voice;

/// <summary>What of a line's text is said aloud.</summary>
internal static partial class SpokenText
{
    /// <summary>The text without the names the game puts in, which no voice file says.</summary>
    public static string WithoutTags(string text) => Tags().Replace(text, "").Trim();

    /// <summary>The words alone, without directions for the actor either.</summary>
    public static string Words(string text) => Loose().Replace(Spaces().Replace(Directions().Replace(Tags().Replace(text, ""), " "), " "), "$1").Trim();

    /// <summary>Whether there is anything to say.</summary>
    public static bool Says(string text) => text.Any(char.IsLetterOrDigit);

    [GeneratedRegex("<[^<>]*>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\([^()]*\)|\[[^\[\]]*\]|\{[^{}]*\}|\*[^*]+\*")]
    private static partial Regex Directions();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    // what a name or direction taken out leaves before a mark
    [GeneratedRegex(@" ([,.!?;:])")]
    private static partial Regex Loose();
}
