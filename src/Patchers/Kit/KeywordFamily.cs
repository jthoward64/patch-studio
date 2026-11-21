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
/// <param name="Plugins">The plugins that define the family's keywords, when not any plugin; theirs are offered even where another plugin's keyword wins the editor ID.</param>
/// <param name="Notes">Names and descriptions for keywords whose editor IDs do not explain them, by editor ID.</param>
/// <param name="Group">The Traits' <see cref="Contract.TraitInfo.Group"/>.</param>
/// <param name="OfficialTag">Also matches the prefix after an official content tag, a Creation Club one such as <c>ccBGSSSE025_</c> or a DLC one such as <c>DLC04_</c>.</param>
/// <param name="KeywordType">Contains the keywords of this Fallout 4 keyword type, whatever their editor IDs; the prefix only shortens display names.</param>
/// <param name="SplitAfter">Splits the family's category by the first word after this, such as <c>Body</c> in <c>OCF_BodyCuirass</c> after <c>OCF_</c>.</param>
/// <param name="Words">Names for those words where they are abbreviated, such as <c>Material</c> for <c>Mat</c>.</param>
/// <param name="GroupName">The Traits' <see cref="Contract.TraitInfo.GroupName"/>.</param>
/// <param name="Created">
/// The family's editor IDs where its mod creates the keywords at runtime, as KID creates one it is given by an editor ID no plugin defines; each is
/// offered as the loaded keyword of that editor ID, or by editor ID.
/// </param>
/// <param name="CreatedBy">The plugin of the mod creating <see cref="Created"/>; while it is inactive they are offered only as <see cref="Contract.IModlistContext.OffersMissing"/> asks.</param>
/// <param name="Needs">
/// Keywords a framework reads only alongside a keyword of the family, by editor ID; its Trait adds them with it, and one of an exclusive group
/// removes what the others need and it does not.
/// </param>
/// <param name="Suffix">Editor IDs may end with it; it is left out of display names.</param>
/// <param name="Description">What its keywords do in game, for those without a note of their own.</param>
public sealed partial record KeywordFamily(
    string Category,
    string Prefix,
    IReadOnlySet<string> RecordTypes,
    string? ExclusiveGroup = null,
    IReadOnlySet<string>? Only = null,
    IReadOnlySet<string>? Plugins = null,
    IReadOnlyDictionary<string, KeywordNote>? Notes = null,
    string? Group = null,
    bool OfficialTag = false,
    string? KeywordType = null,
    string? SplitAfter = null,
    IReadOnlyDictionary<string, string>? Words = null,
    string? GroupName = null,
    IReadOnlySet<string>? Created = null,
    string? CreatedBy = null,
    IReadOnlyDictionary<string, IReadOnlyList<string>>? Needs = null,
    string? Suffix = null,
    string? Description = null)
{
    /// <summary>A keyword's display name from its editor ID, less the prefix and suffix.</summary>
    public string NameOf(string editorId) =>
        DisplayNames.FromEditorId(Stem(editorId) is var stem && Suffix is { } suffix && stem.EndsWith(suffix, StringComparison.Ordinal) ? stem[..^suffix.Length] : stem, Prefix);

    /// <summary>The word after <see cref="SplitAfter"/> that names a keyword's part of the family, as <see cref="Words"/> names it; null when there is none.</summary>
    public string? WordOf(string editorId) =>
        SplitAfter is { } split && Stem(editorId) is var stem && stem.StartsWith(split, StringComparison.Ordinal) && FirstWord().Match(stem[split.Length..]) is { Success: true } word
            ? Words?.GetValueOrDefault(word.Value) ?? word.Value
            : null;

    /// <param name="editorId">The keyword's editor ID.</param>
    /// <param name="plugin">The plugin defining it.</param>
    /// <param name="keywordType">Its Fallout 4 keyword type; null for none.</param>
    public bool Contains(string editorId, ModKey plugin, string? keywordType = null) =>
        Created is null
        && (KeywordType is null ? Stem(editorId) is var stem && stem.StartsWith(Prefix, StringComparison.Ordinal) && stem.Length > Prefix.Length : keywordType == KeywordType)
        && (Only?.Contains(editorId) ?? true)
        && (Plugins?.Contains(plugin.FileName.String) ?? true);

    /// <summary>The part of an editor ID the prefix starts: past an official content tag when the family allows one.</summary>
    public string Stem(string editorId) => OfficialTag && OfficialContentTag().Match(editorId) is { Success: true } tag ? editorId[tag.Length..] : editorId;

    [GeneratedRegex("^(cc[A-Za-z0-9]*|DLC[0-9]*)_")]
    private static partial Regex OfficialContentTag();

    // a capitalised word, or a lower-case one leading the rest
    [GeneratedRegex("^([A-Z][a-z]+|[a-z]+)")]
    private static partial Regex FirstWord();
}
