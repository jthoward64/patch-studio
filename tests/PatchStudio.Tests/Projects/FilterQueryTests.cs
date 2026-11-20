// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class FilterQueryTests
{
    private static readonly FilterOffer Nord = Offer(FilterKinds.Race, "Nord (NordRace)");
    private static readonly FilterOffer Khajiit = Offer(FilterKinds.Race, "Khajiit (KhajiitRace)");
    private static readonly FilterOffer Heavy = Offer(FilterKinds.Keyword, "ArmorHeavy");
    private static readonly FilterOffer HeavyHelmet = Offer(FilterKinds.Keyword, "ArmorHeavyHelmet");
    private static readonly FilterOffer Changed = Offer(FilterKinds.Changed, "");
    private static readonly FilterOffer[] Offers = [Nord, Khajiit, Heavy, HeavyHelmet, Changed];

    [Theory]
    [InlineData("race:nord", "Nord (NordRace)", false)]
    [InlineData(" RACE: Khaj ", "Khajiit (KhajiitRace)", false)]
    [InlineData("-race:nord", "Nord (NordRace)", true)]
    [InlineData("kw:armorheavy", "ArmorHeavy", false)]
    [InlineData("-kw:helmet", "ArmorHeavyHelmet", true)]
    [InlineData("changed:", "", false)]
    [InlineData("-changed:", "", false)]
    public void ATypedFilterNamesTheOneValueOfItsKindByWholeNameThenStartThenPartAndAMinusTurnsItAround(string text, string name, bool negated)
    {
        FilterQuery.Prefixed(text).ShouldBeTrue();
        var (offer, isNegated) = FilterQuery.Parse(text, Offers).ShouldNotBeNull();
        (offer.Name, isNegated).ShouldBe((name, negated));
    }

    [Theory]
    [InlineData("race:race", true)]
    [InlineData("race:argonian", true)]
    [InlineData("kw:armor", true)]
    [InlineData("slot:32", true)]
    [InlineData("nord", false)]
    [InlineData("color:red", false)]
    [InlineData(":nord", false)]
    public void TextNamingNoValueOrSeveralAddsNothingAndOnlyAKnownPrefixIsTyping(string text, bool prefixed)
    {
        FilterQuery.Parse(text, Offers).ShouldBeNull();
        FilterQuery.Prefixed(text).ShouldBe(prefixed);
    }

    private static FilterOffer Offer(FilterKind kind, string name) => new(kind, name, name, new RowTest(_ => true));
}
