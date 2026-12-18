// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

public sealed class DistributionTests
{
    private readonly NpcGroup _bandits = new(NpcGroupKind.Faction, FakeRecords.Keyword("BanditFaction"));
    private readonly Mutagen.Bethesda.Plugins.FormKey _sword = FakeRecords.Keyword("Sword");
    private readonly Mutagen.Bethesda.Plugins.FormKey _list = FakeRecords.Keyword("LItemSwords");

    [Fact]
    public void AnItemGivenToAGroupGoesInTheirInventoryAndAFactionPerkOrSpellInTheirListAtTheRankSpidGives()
    {
        new Distribution(_sword, new(_bandits, null, Count: 3)).Rule("Weapon").ShouldBe(
            new Rule(new AllOf([new RecordTypeIs("Npc"), new InList(RecordList.Factions, _bandits.Form)]), [new DistributeItem(_sword, Count: 3)]));
        new Distribution(_sword, new(_bandits, null)).Rule("Faction").Changes.ShouldBe([new AddEntry(RecordList.Factions, _sword, 1)]);
        new Distribution(_sword, new(_bandits, null)).Rule("Perk").Changes.ShouldBe([new AddEntry(RecordList.Perks, _sword, 1)]);
        new Distribution(_sword, new(_bandits, null)).Rule("Spell").Changes.ShouldBe([new AddEntry(RecordList.Spells, _sword)]);
        new Distribution(_sword, new(_bandits, null)).Rule("Shout").Changes.ShouldBe([new AddEntry(RecordList.Spells, _sword)]);
    }

    [Fact]
    public void ARecordGivenIntoAListIsThatListsRuleAsAnEditMadeOnItIs() =>
        new Distribution(_sword, new(null, _list, 5, 2)).Rule("Weapon").ShouldBe(Rule.For(new Edit(_list, new DistributeItem(_sword, 5, 2))));

    [Theory]
    [InlineData("Weapon")]
    [InlineData("Faction")]
    [InlineData("Perk")]
    [InlineData("Spell")]
    public void EachRuleReadsBackAsItsDistribution(string recordType)
    {
        foreach (var target in new DistributionTarget[] { new(_bandits, null), new(null, _list, 5, 2) })
        {
            var made = new Distribution(_sword, target);
            Distribution.Of(made.Rule(recordType)).ShouldBe(made);
        }
    }

    [Fact]
    public void AnOutfitGivenToAGroupIsTheirDefaultOutfitAndALevelRangeNarrowsTheGroupAndReadsBack()
    {
        var made = new Distribution(_sword, new(_bandits, null, Levels: new LevelRange(5, null)));
        made.Rule("Outfit").ShouldBe(new Rule(
            new AllOf([new RecordTypeIs("Npc"), _bandits.Filter, new InRange(RecordField.Level, 5, null)]),
            [new SetLink(RecordLink.DefaultOutfit, _sword)]));
        Distribution.Of(made.Rule("Outfit")).ShouldBe(made);
        var levelled = new Distribution(_sword, new(_bandits, null, Count: 2, Levels: new LevelRange(3, 18)));
        Distribution.Of(levelled.Rule("Weapon")).ShouldBe(levelled);
        Distribution.Of(new Rule(new AllOf([new RecordTypeIs("Npc"), _bandits.Filter, new Chance(50)]), [new DistributeItem(_sword)])).ShouldBeNull();
    }

    [Fact]
    public void ARuleDoingMoreOrOtherOrReadFromAFileIsNoDistribution()
    {
        var group = new AllOf([new RecordTypeIs("Npc"), _bandits.Filter]);
        Distribution.Of(new Rule(group, [new DistributeItem(_sword), new DistributeItem(_list)])).ShouldBeNull();
        Distribution.Of(new Rule(group, [new DistributeItem(_sword, Level: 3)])).ShouldBeNull();
        Distribution.Of(new Rule(group, [new AddEntry(RecordList.Factions, _sword, 3)])).ShouldBeNull();
        Distribution.Of(new Rule(group, [new AddEntry(RecordList.Packages, _sword)])).ShouldBeNull();
        Distribution.Of(new Rule(new AllOf([new RecordTypeIs("Npc"), _bandits.Filter, new HasKeyword(new KeywordForm(_list))]), [new DistributeItem(_sword)])).ShouldBeNull();
        Distribution.Of(new Rule(new AllOf([new RecordTypeIs("Armor"), _bandits.Filter]), [new DistributeItem(_sword)])).ShouldBeNull();
        Distribution.Of(new Rule(new FormIs(_list), [new DistributeItem(_sword, Once: true)])).ShouldBeNull();
        Distribution.Of(new Rule(new FormIs(_list), [new DistributeItem(_sword)], new RuleSource("a.ini", 1))).ShouldBeNull();
        Distribution.Of(new Rule(new FormIs(_list), [new AddKeyword(new KeywordForm(_sword))])).ShouldBeNull();
    }

    [Fact]
    public void TheSelectedRecordsTargetsAreListedOnceEachWithTheRulesGivingThemThere()
    {
        var axe = FakeRecords.Keyword("Axe");
        var other = FakeRecords.Keyword("Other");
        var toBandits = new DistributionTarget(_bandits, null);
        var intoList = new DistributionTarget(null, _list, 5, 2);
        static Rule Of(Mutagen.Bethesda.Plugins.FormKey record, DistributionTarget target) => new Distribution(record, target).Rule("Weapon");
        Rule[] rules = [Of(_sword, intoList), Rule.For(new Edit(_sword, new SetName("Sword"))), Of(_sword, toBandits), Of(axe, intoList), Of(other, toBandits)];

        var given = Distributions.Of(rules, new HashSet<Mutagen.Bethesda.Plugins.FormKey> { _sword, axe });

        given.Select(g => g.Target).ShouldBe([intoList, toBandits]);
        given[0].Records.ShouldBe([_sword, axe]);
        given[1].Rules.ShouldBe([rules[2]]);
        Distributions.TakeBack(given[0]).ShouldBe([new RemoveRule(rules[0]), new RemoveRule(rules[3])]);
    }

    [Fact]
    public void ARecordIsGivenIntoAListAtALevelAndCountIntoAContainerByCountAndIntoAnOutfitAsItIs()
    {
        Distributions.Into(_list, "LeveledItem", 5, 2).ShouldBe(new DistributionTarget(null, _list, 5, 2));
        Distributions.Into(_list, "LeveledSpell", 5, 2).ShouldBe(new DistributionTarget(null, _list, 5, 2));
        Distributions.Into(_list, "Container", 5, 2).ShouldBe(new DistributionTarget(null, _list, 1, 2));
        Distributions.Into(_list, "Outfit", 5, 2).ShouldBe(new DistributionTarget(null, _list));
        Distributions.To(_bandits, 3).ShouldBe(new DistributionTarget(_bandits, null, 1, 3));
    }

    [Fact]
    public void ARecordGoesIntoAFormListAsAFormOnceAndTheRuleReadsBackAsThatTarget()
    {
        var target = Distributions.Into(_list, "FormList", 5, 2);
        var rule = new Distribution(_sword, target).Rule("Weapon");

        target.ShouldBe(new DistributionTarget(null, _list, Listed: true));
        rule.ShouldBe(new Rule(new FormIs(_list), [new AddToFormList(_sword)]));
        Distribution.Of(rule).ShouldBe(new Distribution(_sword, target));
        Distribution.Of(new Rule(new FormIs(_list), [new AddToFormList(_sword, new FormListEntry(_list, _sword))])).ShouldBeNull();
        Distributions.Give(target, [_sword], "Weapon", [rule]).ShouldBeEmpty();
    }

    [Fact]
    public void GivingAddsARuleForEachRecordNotGivenThereAlreadyKeepingTheTargetAsTheRuleSaysIt()
    {
        var axe = FakeRecords.Keyword("Axe");
        var given = new Distribution(_sword, new(_bandits, null)).Rule("Perk");

        var actions = Distributions.Give(new(_bandits, null, 4, 9), [_sword, axe, axe], "Perk", [given]);

        actions.ShouldBe([new AddRule(new Distribution(axe, new(_bandits, null)).Rule("Perk"))]);
        Distributions.Kept(new(_bandits, null, 4, 9), "Weapon").ShouldBe(new DistributionTarget(_bandits, null, 1, 9));
        Distributions.Kept(new(null, _list, 4, 9), "Weapon").ShouldBe(new DistributionTarget(null, _list, 4, 9));
    }
}
