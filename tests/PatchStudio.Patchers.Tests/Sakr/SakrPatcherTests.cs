// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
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

        traits.Select(t => (t.Info.DisplayName, t.Info.Category, t.Info.ExclusiveGroup)).ShouldBe(
        [
            ("Normal", "Female: Bra", "Female/bra"),
            ("Bikini", "Female: Bra", "Female/bra"),
            ("Sheer", "Female: Bra", null),
        ]);
        traits.Single(t => t.Info.Name == "sakr_kwd_braBikini").Expand(modlist.Context(top)).ShouldBe(
        [
            new RemoveKeyword(top.FormKey, new KeywordForm(normal.FormKey)),
            new AddKeyword(top.FormKey, new KeywordForm(bikini.FormKey)),
        ]);
    }
}
