// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class FilterQueryTests
{
    private static readonly FilterOffer[] Offers =
    [
        Race("Nord", "NordRace"),
        Race("Nord", "NordRaceVampire"),
        Race("Nord", "NordRaceAstrid"),
        Race("Khajiit", "KhajiitRace"),
        Offer(FilterKinds.Keyword, "ArmorHeavy"),
        Offer(FilterKinds.Keyword, "ArmorHeavyHelmet"),
        Offer(FilterKinds.Changed, ""),
        Offer(FilterKinds.Flag, "Done"),
    ];

    [Theory]
    [InlineData("race:nord", false, "Nord (NordRace)", "Nord (NordRaceVampire)", "Nord (NordRaceAstrid)")]
    [InlineData("-race:NordRace", true, "Nord (NordRace)")]
    [InlineData("race:nord (nordracevampire)", false, "Nord (NordRaceVampire)")]
    [InlineData(" RACE: Khaj ", false, "Khajiit (KhajiitRace)")]
    [InlineData("race:astrid", false, "Nord (NordRaceAstrid)")]
    [InlineData("kw:armorheavy", false, "ArmorHeavy")]
    [InlineData("-kw:helmet", true, "ArmorHeavyHelmet")]
    [InlineData("changed:", false, "")]
    public void ATypedFilterNamesEveryValueAWholeNameOrEditorIdEqualsElseTheOneItStartsOrIsPartOfAndAMinusTurnsItAround(string text, bool negated, params string[] names)
    {
        FilterQuery.Prefixed(text).ShouldBeTrue();
        var typed = FilterQuery.Parse(text, Offers).ShouldNotBeNull();
        (typed.Problem, typed.Negated).ShouldBe((null, negated));
        typed.Values.Select(v => v.Name).ShouldBe(names);
    }

    [Theory]
    [InlineData("race:nordr", "Many", 3)]
    [InlineData("kw:armor", "Many", 2)]
    [InlineData("race:argonian", "None", 0)]
    [InlineData("slot:32", "None", 0)]
    [InlineData("-changed:", "NotNegatable", 0)]
    [InlineData("-flag:done", "NotNegatable", 0)]
    public void TextNamingNoValueOrSeveralOrTurningAroundAKindThatCannotBeSaysWhyAndAddsNothing(string text, string why, int count)
    {
        var typed = FilterQuery.Parse(text, Offers).ShouldNotBeNull();
        typed.Values.ShouldBeEmpty();
        var (kind, value) = (text.TrimStart('-').Split(':')[0], text.Split(':')[1]);
        var name = FilterKinds.All.Single(k => k.Prefix == kind).Name;
        typed.Problem.ShouldBe(why switch
        {
            "Many" => Formats.Format(Formats.ChipTypedMany, count, name, value),
            "None" => Formats.Format(Formats.ChipTypedNone, name, value),
            _ => Formats.Format(Formats.ChipTypedNotNegatable, name),
        });
    }

    [Theory]
    [InlineData("nord")]
    [InlineData("color:red")]
    [InlineData(":nord")]
    public void TextWithoutAKnownPrefixIsASearch(string text)
    {
        FilterQuery.Prefixed(text).ShouldBeFalse();
        FilterQuery.Parse(text, Offers).ShouldBeNull();
    }

    private static FilterOffer Race(string name, string editorId) =>
        new(FilterKinds.Race, $"{name} ({editorId})", editorId, new RowTest(_ => true), terms: [$"{name} ({editorId})", name, editorId]);

    private static FilterOffer Offer(FilterKind kind, string name) => new(kind, name, name, new RowTest(_ => true));
}
