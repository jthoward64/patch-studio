// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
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
    public void OffersAFrameworksOwnKeywordWhereAnotherPluginsCopyWinsItsEditorId()
    {
        var update = new Skyrim.SkyrimMod(ModKey.FromFileName("Update.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        var cloak = update.Keywords.AddNew("WAF_ClothingCloak");
        var other = new Skyrim.SkyrimMod(ModKey.FromFileName("Other.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        other.Keywords.AddNew("WAF_ClothingCloak");
        var armor = other.Armors.AddNew("Cloak");
        var modlist = new TestModlist(GameRelease.SkyrimSE, update, other);

        var trait = BuiltPatchers.Open("packs", modlist).Traits.ShouldHaveSingleItem();

        trait.Expand(modlist.Context(armor)).ShouldHaveSingleItem().Change.ShouldBe(new AddKeyword(new KeywordForm(cloak.FormKey)));
    }

    [Fact]
    public void OffersBoobiesKeywordsForKidToCreateWhileItsPluginIsActiveSplitByWhatTheyAreFor()
    {
        var boobies = new Skyrim.SkyrimMod(ModKey.FromFileName("BOOBIES_ImmersiveIcons.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var spear = boobies.Weapons.AddNew("IronSpear");
        var cuirass = boobies.Armors.AddNew("IronCuirass");
        var modlist = new TestModlist(GameRelease.SkyrimSE, boobies);

        var session = BuiltPatchers.Open("packs", modlist);

        session.Traits.Count.ShouldBe(148);
        session.Traits.Count(t => t.Info.Name.StartsWith("BoobiesArmor", StringComparison.Ordinal)).ShouldBe(114);
        session.Traits.Count(t => t.Info.Name.StartsWith("BoobiesWeapType", StringComparison.Ordinal)).ShouldBe(23);
        session.Traits.Count(t => t.Info.Name.StartsWith("BoobiesBookType", StringComparison.Ordinal)).ShouldBe(11);
        var trait = session.Traits.Single(t => t.Info.Name == "BoobiesWeapTypeSpear");
        (trait.Info.DisplayName, trait.Info.Category, trait.Info.Group, trait.Info.Missing).ShouldBe(("Spear", "BOOBIES: Weapon", "BOOBIES", null));
        session.Traits.Single(t => t.Info.Name == "BoobiesArmorBraLight").Info.DisplayName.ShouldBe("Bra Light");
        trait.AppliesTo(modlist.Context(cuirass)).ShouldBeFalse();
        trait.Expand(modlist.Context(spear)).ShouldHaveSingleItem().Change.ShouldBe(new AddKeyword(new RuntimeKeyword("BoobiesWeapTypeSpear")));
        session.Layout.ShouldBeOfType<TraitSection>().Children.Select(c => c.Name).ShouldBe(["BOOBIES: Armor", "BOOBIES: Weapon", "BOOBIES: Book"]);
    }

    [Fact]
    public void OffersBoobiesKeywordsWithoutItsPluginOnlyWhenAskedNamingThePlugin()
    {
        var other = new Skyrim.SkyrimMod(ModKey.FromFileName("Other.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var modlist = new TestModlist(GameRelease.SkyrimSE, other);

        BuiltPatchers.Open("packs", modlist).Traits.ShouldBeEmpty();

        modlist.OffersMissing = true;
        BuiltPatchers.Open("packs", modlist).Traits.Select(t => t.Info.Missing).Distinct().ShouldBe(["BOOBIES_ImmersiveIcons.esp"]);
    }

    [Fact]
    public void OffersACreatedKeywordAPluginDefinesAsThatPluginsKeyword()
    {
        var boobies = new Skyrim.SkyrimMod(ModKey.FromFileName("BOOBIES_ImmersiveIcons.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var weapons = new Skyrim.SkyrimMod(ModKey.FromFileName("Weapons.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var defined = weapons.Keywords.AddNew("BoobiesWeapTypeSpear");
        var spear = weapons.Weapons.AddNew("IronSpear");
        var modlist = new TestModlist(GameRelease.SkyrimSE, boobies, weapons);

        var traits = BuiltPatchers.Open("packs", modlist).Traits;

        traits.Count(t => t.Info.Name == "BoobiesWeapTypeSpear").ShouldBe(1);
        traits.Single(t => t.Info.Name == "BoobiesWeapTypeSpear").Expand(modlist.Context(spear)).ShouldHaveSingleItem().Change
            .ShouldBe(new AddKeyword(new KeywordForm(defined.FormKey)));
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
