// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

public sealed class FilterMeaningTests
{
    private static readonly HasKeyword Heavy = new(new KeywordForm(FakeRecords.Keyword("ArmorHeavy")));
    private static readonly HasKeyword Light = new(new KeywordForm(FakeRecords.Keyword("ArmorLight")));
    private static readonly HasKeyword Cuirass = new(new KeywordForm(FakeRecords.Keyword("ArmorCuirass")));
    private static readonly DefinedIn Dawnguard = new("Dawnguard.esm", TextCase.AsciiInsensitive);

    [Fact]
    public void TheSameTestsCombinedTheSameWayMeanTheSameHoweverWritten()
    {
        // every of, then one of, then one of some plugins, as KID writes them out in '+' groups
        var rule = new AllOf([new RecordTypeIs("Armor"), Cuirass, new AnyOf([Heavy, Light]), new AnyOf([Dawnguard]), new Negated(new AnyOf([]))]);
        var kid = new AllOf([new RecordTypeIs("Armor"), new AnyOf([new AllOf([Cuirass, Heavy, Dawnguard]), new AllOf([Light, Dawnguard, Cuirass])])]);

        FilterMeaning.Compare(rule, kid, "Armor").ShouldBeNull();
    }

    [Fact]
    public void ATestOnlyOneSideMakesIsNamed()
    {
        var rule = new AllOf([new RecordTypeIs("Armor"), Heavy]);
        var read = new AllOf([new RecordTypeIs("Armor"), new AnyOf([Heavy, new EffectHasKeyword(Heavy.Keyword)])]);

        var difference = FilterMeaning.Compare(rule, read, "Armor").ShouldNotBeNull();

        difference.OnlyOther.ShouldBe([new EffectHasKeyword(Heavy.Keyword)]);
        difference.OnlyFirst.ShouldBeEmpty();
    }

    [Fact]
    public void TheSameTestsCombinedDifferentlyDifferWithNothingNamed()
    {
        var difference = FilterMeaning.Compare(new AllOf([Heavy, Light]), new AnyOf([Heavy, Light]), "Armor").ShouldNotBeNull();

        (difference.OnlyOther.Count, difference.OnlyFirst.Count).ShouldBe((0, 0));
    }

    [Fact]
    public void ARecordTypeTestIsDecidedByTheRulesType() =>
        FilterMeaning.Compare(new AllOf([new RecordTypeIs("Armor"), Heavy]), new AnyOf([new AllOf([new RecordTypeIs("Armor"), Heavy]), new RecordTypeIs("Weapon")]), "Armor")
            .ShouldBeNull();

    [Fact]
    public void TestsWrittenWithDifferentCaseRulesDiffer() =>
        FilterMeaning.Compare(Dawnguard, Dawnguard with { Case = TextCase.Exact }, "Armor").ShouldNotBeNull()
            .ShouldSatisfyAllConditions(d => d.OnlyOther.ShouldBe([Dawnguard with { Case = TextCase.Exact }]), d => d.OnlyFirst.ShouldBe([Dawnguard]));
}
