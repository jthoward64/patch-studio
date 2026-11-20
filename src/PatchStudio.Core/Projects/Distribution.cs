// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Projects;

/// <summary>Where a record is given: to a group of NPCs, or into one leveled list, outfit, container or form list.</summary>
/// <param name="Group">The NPCs given it; null when it goes into <paramref name="Into"/>.</param>
/// <param name="Into">The leveled list, outfit, container or form list it goes into; null when a group is given it.</param>
/// <param name="Level">The level a leveled list offers it at; 1 elsewhere.</param>
/// <param name="Count">How many; 1 for a faction, perk or spell.</param>
/// <param name="Listed">Whether <paramref name="Into"/> is a form list, which takes the record as a form once.</param>
public sealed record DistributionTarget(NpcGroup? Group, FormKey? Into, short Level = 1, short Count = 1, bool Listed = false);

/// <summary>A rule as the Distribute section shows it: one record given to one target.</summary>
/// <param name="Record">What is given.</param>
/// <param name="Target">Where.</param>
public sealed record Distribution(FormKey Record, DistributionTarget Target)
{
    /// <summary>The NPC list a faction, perk or spell joins; null for an item, which goes in their inventory.</summary>
    /// <param name="recordType">The given record's type, as <see cref="IRecordContext.RecordType"/> names it.</param>
    public static RecordList? NpcList(string recordType) => recordType switch
    {
        "Faction" => RecordList.Factions,
        "Perk" => RecordList.Perks,
        "Spell" or "LeveledSpell" or "Shout" => RecordList.Spells,
        _ => null,
    };

    /// <summary>The rule giving it.</summary>
    /// <param name="recordType">The given record's type.</param>
    public Rule Rule(string recordType) => Target switch
    {
        { Group: { } group, Into: null } => new Rule(new AllOf([new RecordTypeIs("Npc"), group.Filter]), [NpcList(recordType) is { } list
            ? new AddEntry(list, Record, Rank(list))
            : new DistributeItem(Record, Count: Target.Count)]),
        { Group: null, Into: { } into, Listed: true } => new Rule(new FormIs(into), [new AddToFormList(Record)]),
        { Group: null, Into: { } into } => new Rule(new FormIs(into), [new DistributeItem(Record, Target.Level, Target.Count)]),
        _ => throw new InvalidOperationException("A distribution goes to a group or into a record"),
    };

    /// <summary>The distribution a rule of the project's own makes; null for a rule that does more or other.</summary>
    public static Distribution? Of(Rule rule) => rule switch
    {
        { Source: not null } => null,
        { Filter: FormIs form, Changes: [DistributeItem { Once: false, ChanceNone: 0 } item] } => new(item.Item, new(null, form.Form, item.Level, item.Count)),
        { Filter: FormIs form, Changes: [AddToFormList { Pair: null } add] } => new(add.Item, new(null, form.Form, Listed: true)),
        { Filter: AllOf { Filters: [RecordTypeIs { RecordType: "Npc" }, var leaf] }, Changes: [var change] } when NpcGroup.Of(leaf) is { } group => change switch
        {
            DistributeItem { Level: 1, Once: false, ChanceNone: 0 } item => new(item.Item, new(group, null, Count: item.Count)),
            AddEntry { List: RecordList.Factions or RecordList.Perks or RecordList.Spells } entry when entry.Rank == Rank(entry.List) => new(entry.Form, new(group, null)),
            _ => null,
        },
        _ => null,
    };

    // the only rank SPID gives, so its writer can say the rule
    private static short Rank(RecordList list) => list is RecordList.Factions or RecordList.Perks ? (short)1 : (short)0;
}
