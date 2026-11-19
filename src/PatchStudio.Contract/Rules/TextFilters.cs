// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;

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
}

/// <summary>One of the record's texts matches; a record without that text never does.</summary>
public sealed record TextMatches(TextSource Source, TextMatch Match, string Text, TextCase Case) : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist)
    {
        var source = Source;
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
                (TextSource.Model, TextMatch.Contains) => record => record.Trait(RecordTrait.Model) is { } model && AsciiText.Lower(model).Contains(lowered, StringComparison.Ordinal),
                (TextSource.Model, TextMatch.Equals) => record => record.Trait(RecordTrait.Model) is { } model && AsciiText.Lower(model) == lowered,
                _ => throw new UnreachableException(),
            };
        }
        return source switch
        {
            TextSource.EditorId => record => Holds(record.EditorId),
            TextSource.Name => record => Holds(record.Name),
            TextSource.KeywordEditorIds => record => record.KeywordEditorIds.Any(Holds),
            TextSource.Model => record => Holds(record.Trait(RecordTrait.Model)),
            _ => throw new UnreachableException(),
        };
    }

    internal override int Cost() => FilterCost.Text;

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
