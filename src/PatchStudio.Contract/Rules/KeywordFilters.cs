// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract.Rules;

/// <summary>The record carries the keyword.</summary>
public sealed record HasKeyword(KeywordRef Keyword) : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist) => Keyword switch
    {
        KeywordForm { FormKey: var form } => record => record.Keywords.Contains(form),
        RuntimeKeyword runtime => Runtime(runtime, modlist.FindKeyword(runtime.EditorId)),
    };

    private static RecordMatch Runtime(RuntimeKeyword keyword, FormKey? loaded) => record => record.HasKeyword(keyword, loaded);

    internal override int Cost() => FilterCost.Lookup;
}

/// <summary>The costliest effect the record carries has the keyword, as <see cref="IRecordContext.EffectKeywords"/> finds it.</summary>
public sealed record EffectHasKeyword(KeywordRef Keyword) : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist) => Keyword switch
    {
        KeywordForm { FormKey: var form } => record => record.EffectKeywords is { } keywords ? keywords.Contains(form) : null,
        RuntimeKeyword runtime => Runtime(runtime, modlist.FindKeyword(runtime.EditorId)),
    };

    private static RecordMatch Runtime(RuntimeKeyword keyword, FormKey? loaded) => record =>
        record.Effect is { } effect ? effect.HasKeyword(keyword, loaded)
        : record.EffectKeywords is { } keywords ? loaded is { } found && keywords.Contains(found)
        : null;

    internal override int Cost() => FilterCost.Derived;
}
