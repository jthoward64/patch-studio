// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract.Rules;

/// <summary>Which of a record's texts a <see cref="TextMatches"/> looks at.</summary>
public enum TextSource
{
    /// <summary>Its editor ID.</summary>
    EditorId,

    /// <summary>Its in-game name.</summary>
    Name,

    /// <summary>The editor ID of any keyword it carries.</summary>
    KeywordEditorIds,

    /// <summary>Its model path, as <see cref="RecordTrait.Model"/> reads it.</summary>
    Model,

    /// <summary>A race's male skeleton model path.</summary>
    MaleSkeletonModel,

    /// <summary>A race's female skeleton model path.</summary>
    FemaleSkeletonModel,
}

/// <summary>How a <see cref="TextMatches"/> compares.</summary>
public enum TextMatch
{
    /// <summary>The whole text.</summary>
    Equals,

    /// <summary>Part of it.</summary>
    Contains,
}

/// <summary>Case sensitivity, as a framework's own comparison has it.</summary>
public enum TextCase
{
    /// <summary>Byte for byte.</summary>
    Exact,

    /// <summary>A to Z match a to z; other characters exactly, as C's <c>tolower</c> and <c>_stricmp</c> compare.</summary>
    AsciiInsensitive,

    /// <summary>As <see cref="AsciiInsensitive"/>, with spaces around the text dropped and backslashes read as slashes, as SkyPatcher compares paths.</summary>
    Path,
}

/// <summary>One of the record's texts matches; a record without that text never does.</summary>
public sealed record TextMatches(TextSource Source, TextMatch Match, string Text, TextCase Case) : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist)
    {
        var source = Source;
        if (Case == TextCase.Path)
        {
            var path = PathText(Text);
            return Match == TextMatch.Contains
                ? record => Texts(record, source).Any(t => PathText(t).Contains(path, StringComparison.Ordinal))
                : record => Texts(record, source).Any(t => PathText(t) == path);
        }
        var lowered = AsciiText.Lower(Text);
        // the record's lowered texts, kept while it stays as it is
        if (Case == TextCase.AsciiInsensitive)
        {
            return (source, Match) switch
            {
                (TextSource.KeywordEditorIds, TextMatch.Contains) => record => AnyContains(record.LoweredKeywordEditorIdList, lowered),
                (TextSource.KeywordEditorIds, TextMatch.Equals) => record => record.LoweredKeywordEditorIdList.Contains(lowered),
                (TextSource.EditorId, TextMatch.Contains) => record => record.LoweredEditorId?.Contains(lowered, StringComparison.Ordinal) == true,
                (TextSource.EditorId, TextMatch.Equals) => record => record.LoweredEditorId == lowered,
                (TextSource.Name, TextMatch.Contains) => record => record.LoweredName?.Contains(lowered, StringComparison.Ordinal) == true,
                (TextSource.Name, TextMatch.Equals) => record => record.LoweredName == lowered,
                (_, TextMatch.Contains) => record => Texts(record, source).Any(t => AsciiText.Lower(t).Contains(lowered, StringComparison.Ordinal)),
                (_, TextMatch.Equals) => record => Texts(record, source).Any(t => AsciiText.Lower(t) == lowered),
                _ => throw new UnreachableException(),
            };
        }
        return source switch
        {
            TextSource.EditorId => record => Holds(record.EditorId),
            TextSource.Name => record => Holds(record.Name),
            TextSource.KeywordEditorIds => record => record.KeywordEditorIds.Any(Holds),
            _ => record => Texts(record, source).Any(Holds),
        };
    }

    internal override int Cost() => FilterCost.Text;

    // the texts of a source read through a record trait
    private static IEnumerable<string> Texts(EffectiveContext record, TextSource source) =>
        (source switch
        {
            TextSource.Model => record.Trait(RecordTrait.Model),
            TextSource.MaleSkeletonModel => record.Trait(RecordTrait.MaleSkeletonModel),
            TextSource.FemaleSkeletonModel => record.Trait(RecordTrait.FemaleSkeletonModel),
            TextSource.EditorId => record.EditorId,
            TextSource.Name => record.Name,
            _ => null,
        }) is { } text ? [text] : source == TextSource.KeywordEditorIds ? record.KeywordEditorIds : [];

    // utility.cpp normalizePath, trim, toLowerCase
    private static string PathText(string text) => AsciiText.Lower(text.Trim(' ')).Replace('\\', '/');

    private static bool AnyContains(List<string> texts, string part)
    {
        foreach (var text in texts)
        {
            if (text.Contains(part, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private bool Holds(string? text) => text is not null && Match switch
    {
        TextMatch.Equals => AsciiText.Equal(text, Text, Case),
        TextMatch.Contains => AsciiText.Contains(text, Text, Case),
        _ => throw new UnreachableException(),
    };
}
