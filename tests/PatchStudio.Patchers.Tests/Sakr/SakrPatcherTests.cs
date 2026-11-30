// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Layout;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Sakr;

public sealed class SakrPatcherTests
{
    [Fact]
    public void OffersSakrKeywordsByEditorIdWithTheirGroups()
    {
        // ids unlike either SAKR version's: the keywords are found by editor ID
        var sakr = new Fallout4Mod(ModKey.FromFileName("SkimpyArmorKeywordResource.esm"), Fallout4Release.Fallout4);
        var normal = sakr.Keywords.AddNew("sakr_kwd_braNormal");
        var bikini = sakr.Keywords.AddNew("sakr_kwd_braBikini");
        sakr.Keywords.AddNew("sakr_kwd_braTagSheer");
        var top = sakr.Armors.AddNew("Top");
        top.Keywords = [normal.ToLink()];
        var modlist = new TestModlist(GameRelease.Fallout4, sakr);

        var traits = BuiltPatchers.Open("sakr", modlist).Traits;

        traits.Select(t => (t.Info.DisplayName, t.Info.Category, t.Info.Section, t.Info.ExclusiveGroup, t.Info.Group)).ShouldBe(
        [
            ("Normal", "Female", "Bra", "Female/bra", "SAKR"),
            ("Bikini", "Female", "Bra", "Female/bra", "SAKR"),
            ("Sheer", "Female", "Bra", null, "SAKR"),
        ]);
        LayoutText.Of(BuiltPatchers.Open("sakr", modlist).Layout).ShouldBe("Section()[Section(Female)[Card(Top)[Select(Bra:sakr_kwd_braNormal,sakr_kwd_braBikini+sakr_kwd_braTagSheer)]]]");
        traits.Single(t => t.Info.Name == "sakr_kwd_braBikini").Expand(modlist.Context(top)).ShouldBe(
        [
            new Edit(top.FormKey, new RemoveKeyword(new KeywordForm(normal.FormKey))),
            new Edit(top.FormKey, new AddKeyword(new KeywordForm(bikini.FormKey))),
        ]);
    }

    [Fact]
    public void WithoutSakrOffersItsKeywordsByEditorIdOnlyWhenMissingModsAreOffered()
    {
        var armors = new Fallout4Mod(ModKey.FromFileName("Armors.esp"), Fallout4Release.Fallout4);
        var top = armors.Armors.AddNew("Top");
        var modlist = new TestModlist(GameRelease.Fallout4, armors);

        BuiltPatchers.Get("sakr").Open(modlist, Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance).Reason.ShouldBe("Needs Skimpy Armor Keyword Resource");
        modlist.OffersMissing = true;
        var bikini = BuiltPatchers.Open("sakr", modlist).Traits.Single(t => t.Info.Name == "sakr_kwd_braBikini");

        bikini.Info.Missing.ShouldBe("Skimpy Armor Keyword Resource");
        bikini.Expand(modlist.Context(top)).ShouldBe([new Edit(top.FormKey, new AddKeyword(new RuntimeKeyword("sakr_kwd_braBikini")))]);
    }

    [Fact]
    public void EachSexsGroupsAreCardsByBodyRegion()
    {
        var modlist = new TestModlist(GameRelease.Fallout4, new Fallout4Mod(ModKey.FromFileName("Armors.esp"), Fallout4Release.Fallout4)) { OffersMissing = true };

        var female = BuiltPatchers.Open("sakr", modlist).Layout.ShouldBeOfType<TraitSection>().Children[0].ShouldBeOfType<TraitSection>();

        female.Children.Select(c => $"{c.Name}: {string.Join(", ", c.ShouldBeOfType<TraitSection>().Children.Select(n => n.Name))}").ShouldBe(
            ["Top: Top armor, Bra, Top", "Bottom: Bottom armor, Panty, Pants, Skirt", "Legs and feet: Stockings, Shoes"], ignoreOrder: true);
    }
}
