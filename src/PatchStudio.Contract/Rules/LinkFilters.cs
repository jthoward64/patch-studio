// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract.Rules;

/// <summary>The record's link names the form; a record without the link never does.</summary>
/// <param name="Link">The link, such as the NPC's class.</param>
/// <param name="Form">The form.</param>
public sealed record LinksTo(RecordLink Link, FormKey Form) : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist) => record => record.Link(Link) == Form;

    internal override int Cost() => FilterCost.Lookup;
}

/// <summary>The record a link names matches a filter, as the load order leaves that record; a record without the link, or linking to one of another type,
/// never does, and it cannot be told where a roll the game makes for that record decides it.</summary>
/// <param name="Link">The link, such as the NPC's race.</param>
/// <param name="RecordType">The linked record's type's name, such as <c>Race</c>.</param>
/// <param name="Filter">What the linked record must match.</param>
public sealed record LinkedRecord(RecordLink Link, string RecordType, RuleFilter Filter) : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist)
    {
        var filter = Filter.Compile(modlist);
        // few records are linked to by many, such as races
        var known = new ConcurrentDictionary<FormKey, bool?>();
        bool? Matches(FormKey form)
        {
            if (modlist.Record(form, RecordType) is not { } record)
            {
                return false;
            }
            var linked = EffectiveContext.From(record, modlist);
            var matches = filter(linked);
            return linked.Possible is { } possible && filter(possible) != matches ? null : matches;
        }
        return record => record.Link(Link) is { } form ? known.GetOrAdd(form, Matches) : false;
    }

    internal override int Cost() => FilterCost.Derived + Filter.Cost();

    internal override (bool True, bool False) Outcomes() => (Filter.Outcomes().True, true);
}
