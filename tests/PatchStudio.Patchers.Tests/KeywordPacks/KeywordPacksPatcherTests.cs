// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Layout;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.KeywordPacks;

public sealed class KeywordPacksPatcherTests
{
    [Fact]
    public void OffersAFrameworksKeywordsOnlyFromItsOwnPlugin()
    {
        var update = new Skyrim.SkyrimMod(ModKey.FromFileName("Update.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        update.Keywords.AddNew("WAF_ClothingCloak");
        var other = new Skyrim.SkyrimMod(ModKey.FromFileName("Other.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        other.Keywords.AddNew("WAF_Lookalike");

        var traits = BuiltPatchers.Open("packs", new TestModlist(GameRelease.SkyrimSE, update, other)).Traits;

        traits.Select(t => (t.Info.Name, t.Info.DisplayName, t.Info.Category, t.Info.Group))
            .ShouldBe([("WAF_ClothingCloak", "Clothing Cloak", "WACCF: Other", "WACCF")]);
    }

    [Fact]
    public void NamesKeywordsWhoseEditorIdsDoNotExplainThemAndLimitsThemToWhatTheyMark()
    {
        var ocf = new Skyrim.SkyrimMod(ModKey.FromFileName("OCF.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        ocf.Keywords.AddNew("OCF_HasEnchantmentT");
        var potion = ocf.Ingestibles.AddNew("Potion");
        var modlist = new TestModlist(GameRelease.SkyrimSE, ocf);

        var trait = BuiltPatchers.Open("packs", modlist).Traits.ShouldHaveSingleItem();

        (trait.Info.DisplayName, trait.Info.Category).ShouldBe(("Enchanted", "OCF: Other"));
        trait.Info.Description.ShouldBe("Armor or a weapon that carries an enchantment; OCF gives it to every enchanted one (OCF_HasEnchantmentT)");
        trait.AppliesTo(modlist.Context(potion)).ShouldBeFalse();
    }

    [Fact]
    public void SplitsOcfByTheWordAfterItsPrefixListingWordsFewKeywordsShareAndOddNamesUnderOther()
    {
        var ocf = new Skyrim.SkyrimMod(ModKey.FromFileName("OCF.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        string[] body = ["OCF_BodyCuirass", "OCF_BodyGown", "OCF_BodyRobe"];
        string[] material = ["OCF_MatDaedric", "OCF_MatEbony", "OCF_MatIron"];
        string[] other = ["OCF_123x", "OCF_HeadHat", "OCF_HeadHood"];
        foreach (var id in body.Concat(material).Concat(other))
        {
            ocf.Keywords.AddNew(id);
        }

        var session = BuiltPatchers.Open("packs", new TestModlist(GameRelease.SkyrimSE, ocf));

        session.Traits.Select(t => (t.Info.Name, t.Info.Category)).OrderBy(t => t.Name, StringComparer.Ordinal).ShouldBe(
            [.. body.Select(id => (id, (string?)"OCF: Body")).Concat(material.Select(id => (id, (string?)"OCF: Material"))).Concat(other.Select(id => (id, (string?)"OCF: Other")))
                .OrderBy(t => t.id, StringComparer.Ordinal)]);
        session.Layout.ShouldBeOfType<TraitSection>().Children.Select(c => c.Name).ShouldBe(["OCF: Body", "OCF: Material", "OCF: Other"]);
    }

    [Fact]
    public void LeavesDeviousDevicesOut()
    {
        var devices = new Fallout4.Fallout4Mod(ModKey.FromFileName("Devious Devices.esm"), Fallout4.Fallout4Release.Fallout4);
        devices.Keywords.AddNew("DD_kwCollar");

        BuiltPatchers.Open("packs", new TestModlist(GameRelease.Fallout4, devices)).Traits.ShouldBeEmpty();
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

        var trait = BuiltPatchers.Open("packs", modlist).Traits.ShouldHaveSingleItem();

        trait.Expand(modlist.Context(armor)).ShouldHaveSingleItem()
            .ShouldBe(new Contract.Edits.Edit(armor.FormKey, new Contract.Edits.AddKeyword(new Contract.Edits.KeywordForm(copy.FormKey))));
    }
}
