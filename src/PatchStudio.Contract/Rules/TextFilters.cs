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
    private readonly string _lowered = AsciiText.Lower(Text);

    /// <inheritdoc/>
    public override bool? Matches(IRecordContext record, IModlistContext modlist) => record switch
    {
        // a record's lowered texts, kept while it stays as it is, each line one text
        EffectiveContext effective when Case == TextCase.AsciiInsensitive && Match == TextMatch.Contains && !_lowered.Contains('\n', StringComparison.Ordinal) =>
            effective.Lowered(Source, modlist) is { } text && text.Contains(_lowered, StringComparison.Ordinal),
        EffectiveContext effective when Case == TextCase.AsciiInsensitive && Match == TextMatch.Equals && Source != TextSource.KeywordEditorIds =>
            effective.Lowered(Source, modlist) == _lowered,
        _ => Slow(record, modlist),
    };

    private bool Slow(IRecordContext record, IModlistContext modlist) => Source switch
    {
        TextSource.EditorId => Holds(record.EditorId),
        TextSource.Name => Holds(record.Name),
        TextSource.KeywordEditorIds => record.Keywords.Any(k => Holds(modlist.KeywordEditorId(k))),
        _ => throw new UnreachableException(),
    };

    private bool Holds(string? text) => text is not null && Match switch
    {
        TextMatch.Equals => AsciiText.Equal(text, Text, Case),
        TextMatch.Contains => AsciiText.Contains(text, Text, Case),
        _ => throw new UnreachableException(),
    };
}
