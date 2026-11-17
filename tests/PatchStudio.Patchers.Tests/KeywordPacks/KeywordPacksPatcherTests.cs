// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.KeywordPacks;

public sealed class KeywordPacksPatcherTests
{
    [Fact]
    public void OffersAFrameworksKeywordsOnlyFromItsOwnPlugin()
    {
        var sakr = new Fallout4.Fallout4Mod(ModKey.FromFileName("SkimpyArmorKeywordResource.esm"), Fallout4.Fallout4Release.Fallout4);
        sakr.Keywords.AddNew("sakr_kwd_Bra");
        var other = new Fallout4.Fallout4Mod(ModKey.FromFileName("Other.esp"), Fallout4.Fallout4Release.Fallout4);
        other.Keywords.AddNew("sakr_kwd_Lookalike");

        var traits = Patchers.Open("packs", new TestModlist(GameRelease.Fallout4, sakr, other)).Traits;

        traits.Select(t => (t.Info.Name, t.Info.DisplayName, t.Info.Category)).ShouldBe([("sakr_kwd_Bra", "Bra", "Skimpy Armor Keyword Resource")]);
    }

    [Fact]
    public void OffersOnlyTheKeywordThatWinsASharedEditorId()
    {
        var sexlab = new Skyrim.SkyrimMod(ModKey.FromFileName("SexLab.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        sexlab.Keywords.AddNew("SexLabNoStrip");
        var body = new Skyrim.SkyrimMod(ModKey.FromFileName("Body.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var copy = body.Keywords.AddNew("SexLabNoStrip");
        var armor = body.Armors.AddNew("Wig");
        var modlist = new TestModlist(GameRelease.SkyrimSE, sexlab, body);

        var trait = Patchers.Open("packs", modlist).Traits.ShouldHaveSingleItem();

        trait.Expand(modlist.Context(armor)).ShouldHaveSingleItem()
            .ShouldBe(new Contract.Edits.AddKeyword(armor.FormKey, new Contract.Edits.KeywordForm(copy.FormKey)));
    }
}
