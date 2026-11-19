// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Rules;

/// <summary>A list of the record holds the form, such as a faction an NPC is in; a record without the list never does.</summary>
public sealed record InList(RecordList List, FormKey Form) : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist) => record => record.Entries(List) is { } entries && entries.Contains(Form);

    internal override int Cost() => FilterCost.Lookup;
}
