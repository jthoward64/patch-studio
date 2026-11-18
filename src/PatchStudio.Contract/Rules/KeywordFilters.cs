// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract.Rules;

/// <summary>The record carries the keyword.</summary>
public sealed record HasKeyword(KeywordRef Keyword) : RuleFilter
{
    /// <inheritdoc/>
    public override bool? Matches(IRecordContext record, IModlistContext modlist) => Keyword switch
    {
        KeywordForm form => record.Keywords.Contains(form.FormKey),
        RuntimeKeyword runtime => record.HasKeyword(runtime.EditorId),
    };
}

/// <summary>The costliest effect the record carries has the keyword, as <see cref="IRecordContext.EffectKeywords"/> finds it.</summary>
public sealed record EffectHasKeyword(KeywordRef Keyword) : RuleFilter
{
    /// <inheritdoc/>
    public override bool? Matches(IRecordContext record, IModlistContext modlist) => record.EffectKeywords is { } keywords
        ? Keyword switch
        {
            KeywordForm form => keywords.Contains(form.FormKey),
            RuntimeKeyword runtime => modlist.FindKeyword(runtime.EditorId) is { } found && keywords.Contains(found),
        }
        : null;
}
