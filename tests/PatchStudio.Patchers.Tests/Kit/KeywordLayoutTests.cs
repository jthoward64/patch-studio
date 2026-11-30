// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Layout;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class KeywordLayoutTests
{
    [Fact]
    public void ACategoryWithSectionsIsAHeadedSectionOfThemEachExclusiveGroupASelectLabelledByItsSection()
    {
        static FakeTrait Trait(string name, string category, string? section = null, string? group = null) => new(name, _ => [], group, category, section: section);

        var layout = KeywordLayout.Build(
        [
            Trait("braOpaque", "Female", "Bra", "bra"),
            Trait("braSheer", "Female", "Bra", "bra"),
            Trait("braStraps", "Female", "Bra"),
            Trait("topFull", "Female", "Top"),
            Trait("plainA", "Plain"),
            Trait("plainB", "Plain"),
        ]);

        LayoutText.Of(layout).ShouldBe("Section()[Section(Female)[Select(Bra:braOpaque,braSheer+braStraps) Checks(Top:topFull)] Checks(Plain:plainA,plainB)]");
    }

    [Fact]
    public void OnlyALoneSelectTakesItsSectionsOtherKeywordsAndOnlyAsManyAsCheckboxesWouldShow()
    {
        static FakeTrait Trait(string name, string section, string? group = null) => new(name, _ => [], group, "Mod", section: section);

        var layout = KeywordLayout.Build(
        [
            Trait("a1", "Two", "a"), Trait("b1", "Two", "b"), Trait("loose", "Two"),
            Trait("g1", "Many", "g"), .. Enumerable.Range(0, KeywordLayout.ListAbove + 1).Select(i => Trait($"m{i}", "Many")),
        ]);

        LayoutText.Of(layout).ShouldBe("Section()[Section(Mod)[Select(Two:a1) Select(:b1) Checks(:loose) Select(Many:g1) List(:m0,m1,m2,m3,m4,m5,m6,m7,m8)]]");
    }

    [Fact]
    public void ASectionOfManyKeywordsIsAListLabelledByIt()
    {
        var layout = KeywordLayout.Build([.. Enumerable.Range(0, KeywordLayout.ListAbove + 1).Select(i => new FakeTrait($"k{i}", _ => [], category: "Mod", section: "Body"))]);

        LayoutText.Of(layout).ShouldBe("Section()[Section(Mod)[List(Body:k0,k1,k2,k3,k4,k5,k6,k7,k8)]]");
    }

    [Fact]
    public void CategoryHelpGoesUnderItsHeadingAndSectionHelpUnderTheSectionsFirstNode()
    {
        static FakeTrait Trait(string name, string category, string? section = null, string? group = null) => new(name, _ => [], group, category, section: section);

        var layout = (TraitSection)KeywordLayout.Build(
            [Trait("braOpaque", "Female", "Bra", "bra"), Trait("braStraps", "Female", "Bra"), Trait("plainA", "Plain")],
            help: (category, section) => section is null ? $"{category} help" : $"{category}/{section} help");

        var female = (TraitSection)layout.Children[0];
        female.Help.ShouldBe("Female help");
        female.Children.ShouldHaveSingleItem().Help.ShouldBe("Female/Bra help");
        layout.Children[1].Help.ShouldBe("Plain help");
    }
}
