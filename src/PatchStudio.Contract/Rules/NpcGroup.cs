// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract.Rules;

/// <summary>What NPCs of a group share.</summary>
public enum NpcGroupKind
{
    /// <summary>They are in the faction.</summary>
    Faction,

    /// <summary>They are of the race.</summary>
    Race,

    /// <summary>They are of the class.</summary>
    Class,

    /// <summary>They carry the keyword.</summary>
    Keyword,
}

/// <summary>The NPCs a rule filter finds by one faction, race, class or keyword.</summary>
/// <param name="Kind">What they share.</param>
/// <param name="Form">The faction, race, class or keyword.</param>
public sealed record NpcGroup(NpcGroupKind Kind, FormKey Form)
{
    /// <summary>The filter finding the group's NPCs, as the record before it.</summary>
    public RuleFilter Filter => Kind switch
    {
        NpcGroupKind.Faction => new InList(RecordList.Factions, Form),
        NpcGroupKind.Race => new LinksTo(RecordLink.Race, Form),
        NpcGroupKind.Class => new LinksTo(RecordLink.Class, Form),
        _ => new HasKeyword(new KeywordForm(Form)),
    };

    /// <summary>The group a filter leaf finds; null for any other filter.</summary>
    public static NpcGroup? Of(RuleFilter filter) => filter switch
    {
        InList { List: RecordList.Factions } list => new(NpcGroupKind.Faction, list.Form),
        LinksTo { Link: RecordLink.Race } link => new(NpcGroupKind.Race, link.Form),
        LinksTo { Link: RecordLink.Class } link => new(NpcGroupKind.Class, link.Form),
        HasKeyword { Keyword: KeywordForm keyword } => new(NpcGroupKind.Keyword, keyword.FormKey),
        _ => null,
    };

    /// <summary>The groups a filter over NPCs tests for, through any and all of; those it excludes are left out.</summary>
    public static IEnumerable<NpcGroup> In(RuleFilter filter) => filter switch
    {
        AllOf all => all.Filters.SelectMany(In),
        AnyOf any => any.Filters.SelectMany(In),
        _ => Of(filter) is { } group ? [group] : [],
    };

    /// <summary>The groups each rule over NPCs alone tests for, once per rule.</summary>
    public static IEnumerable<NpcGroup> Filtered(IEnumerable<Rule> rules) =>
        rules.Where(r => RuleScope.RecordTypes(r.Filter) is { Count: 1 } types && types.Contains("Npc")).SelectMany(r => In(r.Filter).Distinct());
}
