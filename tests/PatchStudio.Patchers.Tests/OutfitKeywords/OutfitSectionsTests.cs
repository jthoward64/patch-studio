// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Layout;
using Shouldly;

namespace PatchStudio.Patchers.Tests.OutfitKeywords;

public sealed class OutfitSectionsTests
{
    private const string AnddPlugin = "Advanced Nudity Detection.esp";

    [Fact]
    public void EveryKeywordOfTheLargeVocabulariesIsInASectionWithOnlyTheOddOnesOutUnderOther()
    {
        var traits = Every();

        string[] large = ["Advanced Nudity Detection, female", "Advanced Nudity Detection, male", "SexLab Aroused", "Outfit Reaction Framework", CaekdFemale, CaekdMale];
        traits.Where(t => large.Contains(t.Info.Category)).ShouldAllBe(t => t.Info.Section != null);
        traits.Where(t => t.Info.Section == "Other").Select(t => t.Info.Name).Distinct().Order(StringComparer.Ordinal).ShouldBe(
        [
            "AND_CoversAll", "AND_CoversAll_Male", "AND_EffectivelyNaked", "AND_EffectivelyNaked_Male", "AND_Ignore", "AND_Microskirt", "AND_Microskirt_Male",
            "AND_NearlyNaked", "AND_NearlyNaked_Male", "AND_NipplePasties", "AND_NipplePasties_Male", "AND_VaginaPasties", "ClothingUnderwear", "ORF_Ignore",
            "SLA_ArmorBondage", "SLA_ArmorHarness", "SLA_ArmorRubber",
        ]);
        traits.Where(t => t.Info.Category is "Modesty" or "Licenses").ShouldAllBe(t => t.Info.Section == null);
        foreach (var vocabulary in traits.Where(t => t.Info.Section != null).GroupBy(t => t.Info.Category))
        {
            vocabulary.SkipWhile(t => t.Info.Section != "Other").ShouldAllBe(t => t.Info.Section == "Other");
        }
    }

    [Fact]
    public void AnAnddPartsKeywordsExcludeEachOtherAsItsScansSettleOnOneButATopsOrBottomsNoCoverStandsApart()
    {
        var traits = Every().ToDictionary(t => t.Info.Name);
        string[] Members(string name) => [.. traits.Values.Where(t => t.Info.ExclusiveGroup == traits[name].Info.ExclusiveGroup).Select(t => t.Info.Name)];

        Members("AND_Bra").ShouldBe(["AND_Bra", "AND_BraT_Low", "AND_BraT", "AND_BraT_High", "AND_Bra_NoCover"]);
        Members("AND_Bra_Male").ShouldBe(["AND_Bra_Male", "AND_BraT_Low_Male", "AND_BraT_Male", "AND_BraT_High_Male", "AND_Bra_NoCover_Male"]);
        Members("AND_ArmorTop").ShouldBe(["AND_ArmorTop", "AND_ArmorTopT_Low", "AND_ArmorTopT", "AND_ArmorTopT_High"]);
        (traits["AND_ArmorTop_NoCover"].Info.Section, traits["AND_ArmorTop_NoCover"].Info.ExclusiveGroup).ShouldBe(("Armor Top", null));
        Members("AND_ChestFlashRisk").ShouldBe(["AND_ChestFlashRiskLow", "AND_ChestFlashRisk", "AND_ChestFlashRiskHigh", "AND_ChestFlashRiskExtreme", "AND_ChestFlashRiskUltra"]);
        traits["AND_ChestFlashRisk"].Info.Section.ShouldBe("Chest Flash Risk");
        Members("AND_ChestCurtain").ShouldBe(["AND_ChestCurtain", "AND_ChestCurtainT"]);
        Members("AND_CString").ShouldBe(["AND_CString", "AND_CStringT_Low", "AND_CStringT", "AND_CStringT_High"]);
        traits["AND_Ignore"].Info.ExclusiveGroup.ShouldBeNull();
        (traits["CoveredNipplesM"].Info.Category, traits["CoveredNipplesM"].Info.Section).ShouldBe((CaekdMale, "Nipples"));
        (traits["UWExposedNipples"].Info.Category, traits["UWExposedNipples"].Info.Section).ShouldBe((CaekdFemale, "Nipples"));
    }

    [Fact]
    public void AnddsFemaleSetIsASelectPerPartUnderItsHeading()
    {
        var root = BuiltPatchers.Open("outfit", Offering()).Layout.ShouldBeOfType<TraitSection>();

        var female = root.Children.OfType<TraitSection>().Single(s => s.Name == "Advanced Nudity Detection, female");
        var parts = Nodes(female).Where(n => n is not TraitSection).ToList();
        parts.OfType<TraitSelect>().Single(s => s.Name == "Bra").Traits.ShouldBe(["AND_Bra", "AND_BraT_Low", "AND_BraT", "AND_BraT_High", "AND_Bra_NoCover"]);
        var top = parts.Single(c => c.Name == "Armor Top").ShouldBeOfType<TraitSelect>();
        top.Traits.ShouldBe(["AND_ArmorTop", "AND_ArmorTopT_Low", "AND_ArmorTopT", "AND_ArmorTopT_High"]);
        top.Toggles.ShouldBe(["AND_ArmorTop_NoCover"]);
        female.Children.Select(c => (c.Name, c.ShouldBeOfType<TraitSection>().Card)).ShouldBe([("Top", true), ("Bottom", true), ("Other", true)]);
        female.Children[^1].ShouldBeOfType<TraitSection>().Children.ShouldHaveSingleItem().ShouldBeOfType<TraitCheckboxes>().Name.ShouldBeNull();
    }

    [Fact]
    public void ACaekdAreaIsOneSelectOfCoveredOrExposedWithExposedByUnderwearOnItsLine()
    {
        var root = BuiltPatchers.Open("outfit", Offering()).Layout;

        var female = ((TraitSection)root).Children.Single(c => c.Name == CaekdFemale);
        var nipples = Nodes(female).OfType<TraitSelect>().Single(s => s.Name == "Nipples");

        nipples.Traits.ShouldBe(["CoveredNipples", "ExposedNipples"], ignoreOrder: true);
        nipples.Toggles.ShouldBe(["UWExposedNipples"]);
    }

    [Fact]
    public void EachVocabularysSectionsAreCardsByBodyRegion()
    {
        var root = BuiltPatchers.Open("outfit", Offering()).Layout.ShouldBeOfType<TraitSection>();
        string Regions(string category) =>
            string.Join("; ", root.Children.Single(c => c.Name == category).ShouldBeOfType<TraitSection>().Children
                .Select(card => $"{card.Name}: {string.Join(", ", ((TraitSection)card).Children.Select(n => n.Name).OfType<string>())}"));

        Regions("Advanced Nudity Detection, female").ShouldBe(
            "Top: Chest Curtain, Chest Flash Risk, Armor Top, Bra; Bottom: Ass Curtain, Pelvic Curtain, Miniskirt, Pelvic Flash Risk, Ass Flash Risk, Armor Bottom, "
            + "Hotpants, Showgirl Skirt, Underwear, Thong, C String; Other: ");
        Regions("Advanced Nudity Detection, male").ShouldBe(
            "Top: Chest Curtain, Chest Flash Risk, Armor Top, Bra; Bottom: Ass Curtain, Pelvic Curtain, Miniskirt, Pelvic Flash Risk, Ass Flash Risk, Armor Bottom, "
            + "Hotpants, Himbo Skirt, Underwear, Thong, Banana Hammock; Other: ");
        Regions("SexLab Aroused").ShouldBe(
            "Whole body: Body outfit, Parts; Top: Chest; Bottom: Bottom, Skirt, Panties; Legs and feet: Legs, Shoes; Accessories: Cape, Jewelry and piercings, Toys; Other: ");
        Regions(CaekdFemale).ShouldBe("Top: Nipples, Navel; Bottom: Genitals, Waist; Other: ");
        Regions(CaekdMale).ShouldBe("Top: Nipples, Navel; Bottom: Genitals, Waist; Other: ");
    }

    [Fact]
    public void CaekdsFemaleAndMaleBandsEachHaveItsHelpAndClothingUnderwearWhichServesBoth()
    {
        var root = BuiltPatchers.Open("outfit", Offering()).Layout.ShouldBeOfType<TraitSection>();

        var bands = root.Children.Where(c => c.Name is CaekdFemale or CaekdMale).ToList();
        bands.Count.ShouldBe(2);
        foreach (var band in bands)
        {
            band.Help.ShouldNotBeNullOrEmpty();
            LayoutText.Of(((TraitSection)band).Children[^1]).ShouldBe("Card(Other)[Checks(:ClothingUnderwear)]");
        }
        Every().Count(t => t.Info.Name == "ClothingUnderwear").ShouldBe(1);
    }

    [Fact]
    public void SexLabArousedOffersOneLengthCutOrHeelPerGarmentAndLeavesWhatStacksAsCheckboxes()
    {
        var root = BuiltPatchers.Open("outfit", Offering()).Layout.ShouldBeOfType<TraitSection>();

        var slaSection = root.Children.OfType<TraitSection>().Single(s => s.Name == "SexLab Aroused");
        var sla = Nodes(slaSection).Where(n => n is not TraitSection).ToList();
        TraitNode[] After(string heading, int count) => [.. sla.SkipWhile(c => c.Name != heading).Take(count)];

        slaSection.Children.Select(c => c.Name).ShouldBe(["Whole body", "Top", "Bottom", "Legs and feet", "Accessories", "Other"]);
        sla.Select(c => c.Name).OfType<string>().ShouldBe(["Body outfit", "Parts", "Chest", "Bottom", "Skirt", "Panties", "Legs", "Shoes", "Cape", "Jewelry and piercings", "Toys"]);

        var bottom = After("Bottom", 1)[0].ShouldBeOfType<TraitSelect>();
        bottom.Traits.ShouldBe(["SLA_PantsNormal", "SLA_MicroHotpants"]);
        bottom.Toggles.ShouldBe(["SLA_PelvicCurtain"]);
        var skirt = After("Skirt", 1)[0].ShouldBeOfType<TraitSelect>();
        skirt.Traits.ShouldBe(["SLA_FullSkirt", "SLA_MiniSkirt", "SLA_MicroSkirt"]);
        skirt.Toggles.ShouldBe(["SLA_ShowgirlSkirt"]);
        After("Panties", 1)[0].ShouldBeOfType<TraitSelect>().Traits.ShouldBe(
            ["SLA_PantiesNormal", "SLA_ThongT", "SLA_ThongLowleg", "SLA_ThongGstring", "SLA_ThongCString", "SLA_PastiesCrotch"]);
        After("Legs", 1)[0].ShouldBeOfType<TraitCheckboxes>().Traits.ShouldBe(["SLA_HasLeggings", "SLA_HasStockings"]);
        After("Shoes", 1)[0].ShouldBeOfType<TraitSelect>().Traits.ShouldBe(["SLA_BootsHeels", "SLA_KillerHeels"]);
        After("Cape", 1)[0].ShouldBeOfType<TraitSelect>().Traits.ShouldBe(["SLA_ArmorCapeFull", "SLA_ArmorCapeMini"]);
        After("Body outfit", 1)[0].ShouldBeOfType<TraitCheckboxes>();
    }

    [Fact]
    public void ASeeThroughBraTakesTheOpaqueBraOffTheItem()
    {
        var armors = new SkyrimMod(ModKey.FromFileName("Armors.esp"), SkyrimRelease.SkyrimSE);
        var andd = Andd();
        var bra = andd.Keywords.Single(k => k.EditorID == "AND_Bra");
        var top = armors.Armors.AddNew("Top");
        top.Keywords = [bra.ToLink()];
        var modlist = new TestModlist(GameRelease.SkyrimSE, andd, armors);

        var seeThrough = BuiltPatchers.Open("outfit", modlist).Traits.Single(t => t.Info.Name == "AND_BraT");

        seeThrough.Expand(modlist.Context(top)).ShouldBe(
        [
            new Edit(top.FormKey, new RemoveKeyword(new KeywordForm(bra.FormKey))),
            new Edit(top.FormKey, new AddKeyword(new KeywordForm(andd.Keywords.Single(k => k.EditorID == "AND_BraT").FormKey))),
        ]);
    }

    private const string CaekdFemale = "Clothing & Armor Exposure Keyword Distribution, female";

    private const string CaekdMale = "Clothing & Armor Exposure Keyword Distribution, male";

    private static IEnumerable<TraitNode> Nodes(TraitNode node) => node is TraitSection section ? section.Children.SelectMany(Nodes).Prepend(node) : [node];

    private static IReadOnlyList<ITrait> Every() => BuiltPatchers.Open("outfit", Offering()).Traits;

    private static TestModlist Offering() => new(GameRelease.SkyrimSE, Andd()) { OffersMissing = true };

    private static SkyrimMod Andd()
    {
        var andd = new SkyrimMod(ModKey.FromFileName(AnddPlugin), SkyrimRelease.SkyrimSE);
        foreach (var (id, editorId) in new (uint, string)[] { (0x804, "AND_Bra"), (0x81D, "AND_BraT"), (0x84A, "AND_BraT_High"), (0x839, "AND_Bra_NoCover"), (0x83B, "AND_ArmorTop_NoCover") })
        {
            andd.Keywords.Add(new Keyword(new FormKey(andd.ModKey, id), SkyrimRelease.SkyrimSE) { EditorID = editorId });
        }
        return andd;
    }
}
