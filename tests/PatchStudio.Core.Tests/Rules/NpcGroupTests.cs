// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using Shouldly;

namespace PatchStudio.Core.Tests.Rules;

public sealed class NpcGroupTests
{
    private readonly NpcGroup _faction = new(NpcGroupKind.Faction, FakeRecords.Keyword("Bandits"));
    private readonly NpcGroup _race = new(NpcGroupKind.Race, FakeRecords.Keyword("Nord"));
    private readonly NpcGroup _class = new(NpcGroupKind.Class, FakeRecords.Keyword("Warrior"));
    private readonly NpcGroup _keyword = new(NpcGroupKind.Keyword, FakeRecords.Keyword("ActorTypeNPC"));

    [Fact]
    public void EachGroupsFilterReadsBackAsTheGroupAndOtherLeavesAsNone()
    {
        foreach (var group in new[] { _faction, _race, _class, _keyword })
        {
            NpcGroup.Of(group.Filter).ShouldBe(group);
        }
        _faction.Filter.ShouldBe(new InList(RecordList.Factions, _faction.Form));
        _race.Filter.ShouldBe(new LinksTo(RecordLink.Race, _race.Form));
        _class.Filter.ShouldBe(new LinksTo(RecordLink.Class, _class.Form));
        _keyword.Filter.ShouldBe(new HasKeyword(new KeywordForm(_keyword.Form)));
        NpcGroup.Of(new InList(RecordList.Perks, _faction.Form)).ShouldBeNull();
        NpcGroup.Of(new LinksTo(RecordLink.DefaultOutfit, _faction.Form)).ShouldBeNull();
        NpcGroup.Of(new HasKeyword(new RuntimeKeyword("Made"))).ShouldBeNull();
    }

    [Fact]
    public void ARulesGroupsAreThoseItTestsForThroughAnyAndAllOfLeavingThoseItExcludesAndRulesNotOnNpcsAlone()
    {
        var npcs = new Rule(new AllOf([new RecordTypeIs("Npc"), _faction.Filter, new AnyOf([_race.Filter, _class.Filter]), new Negated(_keyword.Filter)]), []);
        var twice = new Rule(new AllOf([new RecordTypeIs("Npc"), _faction.Filter, new AnyOf([_faction.Filter])]), []);
        var armor = new Rule(new AllOf([new RecordTypeIs("Armor"), _keyword.Filter]), []);
        var either = new Rule(new AllOf([new AnyOf([new RecordTypeIs("Npc"), new RecordTypeIs("Armor")]), _keyword.Filter]), []);

        NpcGroup.In(npcs.Filter).ShouldBe([_faction, _race, _class]);
        NpcGroup.Filtered([npcs, twice, armor, either]).ShouldBe([_faction, _race, _class, _faction]);
    }
}
