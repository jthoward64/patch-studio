// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Patchers.Kit;

/// <summary>Keywords offered as Traits by editor ID: those starting with a prefix, or an explicit list.</summary>
/// <param name="Category">Groups the Traits in the UI.</param>
/// <param name="Prefix">Editor IDs start with it; it is left out of display names.</param>
/// <param name="RecordTypes">Record types the Traits apply to.</param>
/// <param name="ExclusiveGroup">A record takes one keyword of the family; applying one removes the others.</param>
/// <param name="Only">The family's editor IDs, when not every one with the prefix.</param>
/// <param name="Plugins">The plugins that define the family's keywords, when not any plugin.</param>
/// <param name="Notes">Names and descriptions for keywords whose editor IDs do not explain them, by editor ID.</param>
/// <param name="Group">The Traits' <see cref="Contract.TraitInfo.Group"/>.</param>
/// <param name="CreationClub">Also matches the prefix after a Creation Club tag such as <c>ccBGSSSE025_</c>.</param>
public sealed partial record KeywordFamily(
    string Category,
    string Prefix,
    IReadOnlySet<string> RecordTypes,
    string? ExclusiveGroup = null,
    IReadOnlySet<string>? Only = null,
    IReadOnlySet<string>? Plugins = null,
    IReadOnlyDictionary<string, KeywordNote>? Notes = null,
    string? Group = null,
    bool CreationClub = false)
{
    public bool Contains(string editorId, ModKey plugin) =>
        Stem(editorId) is var stem
        && stem.StartsWith(Prefix, StringComparison.Ordinal)
        && stem.Length > Prefix.Length
        && (Only?.Contains(editorId) ?? true)
        && (Plugins?.Contains(plugin.FileName.String) ?? true);

    /// <summary>The part of an editor ID the prefix starts: past a Creation Club tag when the family allows one.</summary>
    public string Stem(string editorId) => CreationClub && CreationClubTag().Match(editorId) is { Success: true } tag ? editorId[tag.Length..] : editorId;

    [GeneratedRegex("^cc[A-Za-z0-9]*_")]
    private static partial Regex CreationClubTag();
}
