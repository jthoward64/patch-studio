// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.Core.Records;

/// <summary>A record type's name as words, such as <c>Actor Value Information</c> for <c>ActorValueInformation</c>.</summary>
public static partial class RecordKindLabels
{
    // words Mutagen writes as names that read as acronyms
    private static readonly Dictionary<string, string> Acronyms = new(StringComparer.Ordinal) { ["Npc"] = "NPC", ["Npcs"] = "NPCs" };

    public static string Of(string name) =>
        string.Join(' ', Word().Matches(name).Select(w => Acronyms.GetValueOrDefault(w.Value, w.Value)));

    // a capitalised word, a run of capitals before one or at the end, or digits
    [GeneratedRegex("[A-Z]+(?![a-z])|[A-Z]?[a-z]+|[0-9]+")]
    private static partial Regex Word();
}
