// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.OutfitKeywords;

public sealed class OutfitKeywordsPatcherTests
{
    private const string Caekd = "CAEKD - Clothing & Armor Exposure Keyword Distribution.esp";

    private readonly SkyrimMod _update = Plugin("Update.esm", (0x2ED8, "Survival_ArmorCold"));
    private readonly SkyrimMod _andd = Plugin(
        "Advanced Nudity Detection.esp", (0x804, "AND_Bra"), (0x81F, "AND_Thong"), (0x825, "AND_NearlyNaked"), (0x876, "AND_EffectivelyNaked"), (0x881, "AND_EffectivelyNaked_Male"));
    private readonly SkyrimMod _caekd = Plugin(Caekd, (0x800, "ExposedNavel"), (0x801, "ExposedNipples"), (0x806, "CoveredNavel"), (0x807, "CoveredNipples"));
    private readonly SkyrimMod _armors = new(ModKey.FromFileName("Armors.esp"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void OffersTheLoadedKeywordsOfEachTargetMod()
    {
        var traits = BuiltPatchers.Open("outfit", Modlist()).Traits;

        var bra = traits.Single(t => t.Info.Name == "AND_Bra");
        (bra.Info.DisplayName, bra.Info.Category, bra.Info.Group, bra.Info.GroupName).ShouldBe(("Bra", "Advanced Nudity Detection, female", "AND Female", "Advanced Nudity Detection, female"));
        traits.ShouldNotContain(t => t.Info.Name.StartsWith("SLA_", StringComparison.Ordinal));
        traits.ShouldNotContain(t => t.Info.Name == "Survival_ArmorCold");
    }

    [Fact]
    public void OffersAMissingModsKeywordsByTheCataloguesFormsOnlyWhenAsked()
    {
        var top = _armors.Armors.AddNew("Top");
        var modlist = Modlist();
        BuiltPatchers.Open("outfit", modlist).Traits.ShouldNotContain(t => t.Info.Name == "EroticArmor");

        modlist.OffersMissing = true;
        var traits = BuiltPatchers.Open("outfit", modlist).Traits;

        var erotic = traits.Single(t => t.Info.Name == "EroticArmor");
        erotic.Info.Missing.ShouldBe("SexLabAroused.esm");
        erotic.Expand(modlist.Context(top)).ShouldBe([new Edit(top.FormKey, new AddKeyword(new KeywordForm(new FormKey(ModKey.FromFileName("SexLabAroused.esm"), 0x8C7F6))))]);
        // KID creates it, so its framework being installed is all it needs
        var underwear = traits.Single(t => t.Info.Name == "ClothingUnderwear");
        underwear.Info.Missing.ShouldBeNull();
        underwear.Expand(modlist.Context(top)).ShouldBe([new Edit(top.FormKey, new AddKeyword(new RuntimeKeyword("ClothingUnderwear")))]);
        traits.Single(t => t.Info.Name == "AND_Bra").Info.Missing.ShouldBeNull();
    }

    [Fact]
    public void OffersTheNakedKeywordsOnlyOnWhatIsWornInTheBodySlot()
    {
        var harness = Worn("Harness", BipedObjectFlag.Body);
        var corset = Worn("Corset", BipedObjectFlag.Body | BipedObjectFlag.Amulet);
        var choker = Worn("Choker", BipedObjectFlag.Amulet);
        var unslotted = _armors.Armors.AddNew("Unslotted");
        var modlist = Modlist();
        var traits = BuiltPatchers.Open("outfit", modlist).Traits;

        foreach (var name in new[] { "AND_NearlyNaked", "AND_EffectivelyNaked", "AND_EffectivelyNaked_Male" })
        {
            var trait = traits.Single(t => t.Info.Name == name);
            new[] { harness, corset, choker, unslotted }.Select(a => trait.AppliesTo(modlist.Context(a))).ShouldBe([true, true, false, false], name);
            trait.AppliesTo(Slotted(choker, new AddBipedSlot(32))).ShouldBeTrue(name);
            trait.AppliesTo(Slotted(harness, new RemoveBipedSlot(32))).ShouldBeFalse(name);
        }
        traits.Single(t => t.Info.Name == "AND_Bra").AppliesTo(modlist.Context(choker)).ShouldBeTrue();

        // the armor as an earlier layer's slot change leaves it
        EffectiveContext Slotted(Armor armor, Change change) => EffectiveContext.Of(modlist.Context(armor), [new Edit(armor.FormKey, change)], modlist);
    }

    [Fact]
    public void OffersSexLabArousedsMainCuirassKeywordsOnlyOnWhatIsWornInTheBodySlotAndItsSupportiveOnesAnywhere()
    {
        var cuirass = Worn("Cuirass", BipedObjectFlag.Body);
        var choker = Worn("Choker", BipedObjectFlag.Amulet);
        var unslotted = _armors.Armors.AddNew("Unslotted");
        var modlist = Modlist();
        modlist.OffersMissing = true;
        var traits = BuiltPatchers.Open("outfit", modlist).Traits;

        foreach (var name in new[] { "SLA_ArmorPretty", "EroticArmor", "SLA_ArmorSpendex", "SLA_ArmorLewdLeotard", "SLA_ArmorCurtain", "SLA_ArmorHalfNakedBikini", "SLA_ArmorTransparent", "SLA_ArmorHalfNaked", "SLA_ArmorRubber" })
        {
            var trait = traits.Single(t => t.Info.Name == name);
            new[] { cuirass, choker, unslotted }.Select(a => trait.AppliesTo(modlist.Context(a))).ShouldBe([true, false, false], name);
        }
        foreach (var name in new[] { "SLA_ArmorBondage", "SLA_ArmorHarness" })
        {
            traits.Single(t => t.Info.Name == name).AppliesTo(modlist.Context(choker)).ShouldBeTrue(name);
        }
    }

    [Fact]
    public void OppositesReplaceEachOther()
    {
        var covered = _caekd.Keywords.Single(k => k.EditorID == "CoveredNipples");
        var top = _armors.Armors.AddNew("Top");
        top.Keywords = [covered.ToLink()];
        var modlist = Modlist();
        var exposed = BuiltPatchers.Open("outfit", modlist).Traits.Single(t => t.Info.Name == "ExposedNipples");

        exposed.Info.ExclusiveGroup.ShouldBe("CoveredNipples/ExposedNipples");
        exposed.Expand(modlist.Context(top)).ShouldBe(
        [
            new Edit(top.FormKey, new RemoveKeyword(new KeywordForm(covered.FormKey))),
            new Edit(top.FormKey, new AddKeyword(new KeywordForm(_caekd.Keywords.Single(k => k.EditorID == "ExposedNipples").FormKey))),
        ]);
    }

    [Fact]
    public void SuggestsFromWholeWordsInTheName()
    {
        var bikini = _armors.Armors.AddNew("Bikini");
        bikini.Name = "Steel Bikini";
        var plural = _armors.Armors.AddNew("Plural");
        plural.Name = "Bikinis";
        var modlist = Modlist();
        var recipe = BuiltPatchers.Open("outfit", modlist).Recipes.ShouldHaveSingleItem();

        recipe.Suggest(modlist.Context(bikini), RecipeAsks.Shown()).Single(s => s.Trait == "outfit:AND_Bra").Reason.ShouldBe("Name contains \"bikini\"");
        recipe.Suggest(modlist.Context(plural), RecipeAsks.Shown()).ShouldBeEmpty();
        recipe.Traits.ShouldContain("outfit:AND_Bra");
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void ANameLeavesWhatMeshShapeMeasuresToTheMeshItCanMeasure(bool mesh, bool named)
    {
        var bikini = _armors.Armors.AddNew("Bikini");
        bikini.Name = "Steel Bikini";
        var modlist = new TestModlist(GameRelease.SkyrimSE, _update, _andd, _caekd, _armors) { MeshShape = mesh ? new FakeMeshShape { [BodyChecks.Body] = 0.2 } : [] };
        var recipe = BuiltPatchers.Open("outfit", modlist).Recipes.Single(r => r.Info.Name == "suggest");

        var suggested = recipe.Suggest(modlist.Context(bikini), RecipeAsks.Shown()).Select(s => s.Trait).ToList();

        suggested.Contains("outfit:AND_Bra").ShouldBe(named);
        suggested.Contains("outfit:AND_Thong").ShouldBe(named);
        suggested.ShouldContain("vanilla:Survival_ArmorCold");
    }

    [Theory]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    public void AnotherFrameworksKeywordOnlyAssumedLeavesWhatMeshShapeMeasuresToTheMeshItCanMeasure(bool mesh, bool assumed, bool linked)
    {
        var sla = Plugin("SexLabAroused.esm", (0x8F40E, "SLA_MiniSkirt"));
        _andd.Keywords.Add(new Keyword(new FormKey(_andd.ModKey, 0x821), SkyrimRelease.SkyrimSE) { EditorID = "AND_Miniskirt" });
        var skirt = _armors.Armors.AddNew("Skirt");
        skirt.Keywords = [sla.Keywords.Single().ToLink()];
        var modlist = new TestModlist(GameRelease.SkyrimSE, sla, _update, _andd, _caekd, _armors) { MeshShape = mesh ? new FakeMeshShape { [BodyChecks.Body] = 0.2 } : [] };
        var recipe = BuiltPatchers.Open("outfit", modlist).Recipes.Single(r => r.Info.Name == "suggest");

        var ask = RecipeAsks.Shown() with { Assumed = new HashSet<FormKey>(assumed ? [sla.Keywords.Single().FormKey] : []) };

        recipe.Suggest(modlist.Context(skirt), ask).Select(s => s.Trait).Contains("outfit:AND_Miniskirt").ShouldBe(linked);
    }

    [Fact]
    public void WhatTheLinksAddFollowsFromTheSuggestionsAndGoesWithADismissedOne()
    {
        var bikini = _armors.Armors.AddNew("Bikini");
        bikini.Name = "Steel Bikini";
        var modlist = Modlist();
        var sessions = PatcherSessions.Open(BuiltPatchers.All, modlist);
        var context = modlist.Context(bikini);
        IReadOnlyList<SuggestionState> Suggested(params DismissSuggestion[] dismissed) =>
            SuggestionStates.For(
                sessions, GestureReplay.Replay([], sessions, _ => context), [context], modlist,
                SuggestionAsk.Shown(sessions) with { Dismissed = Project.Of(dismissed).Dismissals }, TestContext.Current.CancellationToken);

        var suggested = Suggested();

        suggested.Select(s => s.Trait.QualifiedName).ShouldBeSubsetOf(
            ["outfit:AND_Bra", "outfit:AND_Thong", "outfit:ExposedNavel", "vanilla:Survival_ArmorCold", "outfit:CoveredNipples", "outfit:CoveredNavel", "vanilla:VendorItemArmor"]);
        suggested.Single(s => s.Trait.QualifiedName == "outfit:AND_Bra").Guess.ShouldBeTrue();
        suggested.Single(s => s.Trait.QualifiedName == "outfit:CoveredNipples").Guess.ShouldBeFalse();
        suggested.ShouldContain(s => s.Trait.QualifiedName == "vanilla:Survival_ArmorCold");
        suggested.ShouldAllBe(s => s.Clash == null);
        Suggested(new DismissSuggestion("outfit:suggest", "outfit:AND_Bra", [bikini.FormKey])).Select(s => s.Trait.QualifiedName)
            .ShouldNotContain("outfit:CoveredNipples");
    }

    [Theory]
    [InlineData(0.01, true)]
    [InlineData(0.2, false)]
    public void JewelleryRulesPassOverAnItemKeyedAsANecklaceThatCoversMoreOfTheBodyThanJewellery(double body, bool ignored)
    {
        var skyrim = Plugin("Skyrim.esm", (0x10CD0A, "ClothingNecklace"));
        _andd.Keywords.Add(new Keyword(new FormKey(_andd.ModKey, 0x838), SkyrimRelease.SkyrimSE) { EditorID = "AND_Ignore" });
        var item = _armors.Armors.AddNew("Item");
        item.Keywords = [skyrim.Keywords.Single().ToLink()];
        var modlist = new TestModlist(GameRelease.SkyrimSE, skyrim, _update, _andd, _caekd, _armors) { MeshShape = new FakeMeshShape { [BodyChecks.Body] = body } };
        var recipe = BuiltPatchers.Open("outfit", modlist).Recipes.Single(r => r.Info.Name == "suggest");

        recipe.Suggest(modlist.Context(item), RecipeAsks.Shown()).Select(s => s.Trait).Contains("outfit:AND_Ignore").ShouldBe(ignored);
    }

    [Fact]
    public void SuggestsSturdyByTheArmorRatingAnEarlierLayerLeaves()
    {
        var skyrim = Plugin("Skyrim.esm", (0x6BBD2, "ArmorHeavy"), (0x6C0EC, "ArmorCuirass"));
        var orf = Plugin("Outfit Recognition Framework.esp", (0x817, "ORF_Sturdy"));
        var cuirass = Worn("HeavyCuirass", BipedObjectFlag.Body);
        cuirass.BodyTemplate!.ArmorType = ArmorType.HeavyArmor;
        cuirass.ArmorRating = 30;
        cuirass.Keywords = [.. skyrim.Keywords.Select(k => k.ToLink())];
        var modlist = new TestModlist(GameRelease.SkyrimSE, skyrim, _update, _andd, _caekd, orf, _armors);
        var recipe = BuiltPatchers.Open("outfit", modlist).Recipes.Single(r => r.Info.Name == "suggest");
        List<string> Rated(double rating) =>
            [.. recipe.Suggest(EffectiveContext.Of(modlist.Context(cuirass), [new Edit(cuirass.FormKey, new SetField(RecordField.ArmorRating, rating))], modlist), RecipeAsks.Shown()).Select(s => s.Trait)];

        Rated(30).ShouldNotContain("outfit:ORF_Sturdy");
        Rated(45).ShouldContain("outfit:ORF_Sturdy");
    }

    private Armor Worn(string editorId, BipedObjectFlag slots)
    {
        var armor = _armors.Armors.AddNew(editorId);
        armor.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.Clothing, FirstPersonFlags = slots };
        return armor;
    }

    private TestModlist Modlist() => new(GameRelease.SkyrimSE, _update, _andd, _caekd, _armors);

    private static SkyrimMod Plugin(string name, params (uint Id, string EditorId)[] keywords)
    {
        var mod = new SkyrimMod(ModKey.FromFileName(name), SkyrimRelease.SkyrimSE);
        foreach (var (id, editorId) in keywords)
        {
            mod.Keywords.Add(new Keyword(new FormKey(mod.ModKey, id), SkyrimRelease.SkyrimSE) { EditorID = editorId });
        }
        return mod;
    }
}
