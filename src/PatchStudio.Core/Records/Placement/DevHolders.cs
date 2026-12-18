// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.Core.Records.Placement;

/// <summary>Leveled lists and containers made for development and testing, and copies left behind, none of them handed out in play.</summary>
internal static partial class DevHolders
{
    private static readonly string[] Development = ["QA", "TEST", "DEBUG", "LOBOTOTEST"];

    public static bool Is(string editorId) => Word().Split(editorId).Any(w => Development.Contains(w, StringComparer.OrdinalIgnoreCase)) || Copy().IsMatch(editorId);

    [GeneratedRegex(@"(duplicate|copy)\d+$", RegexOptions.IgnoreCase)]
    private static partial Regex Copy();

    // between words of any case, an acronym and the word after it, and a word and its number
    [GeneratedRegex(@"[\W_]+|(?<=[a-z])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])|(?<=[A-Za-z])(?=\d)")]
    private static partial Regex Word();
}
