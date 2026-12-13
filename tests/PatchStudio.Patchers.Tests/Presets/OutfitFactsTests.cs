// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Facts;
using PatchStudio.Core.Facts;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Presets;
using PatchStudio.Core.Projects;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Presets;

/// <summary>The facts about outfits, the presets saying them, and the patchers' keywords saying them name only what there is.</summary>
public sealed class OutfitFactsTests
{
    [Fact]
    public void EveryQuestionTurnsOnFactsAndStatesThereAreAndDefaultsToOneOfItsOwn()
    {
        List<string> wrong = [];
        foreach (var fact in OutfitFacts.All)
        {
            wrong.AddRange((fact.AskedWhen ?? []).Where(w => !Known(w)).Select(w => $"{fact.Id} asked when {w.Fact}"));
            if (fact.Default is { } state && !fact.States.Contains(state))
            {
                wrong.Add($"{fact.Id} defaults to {state}");
            }
        }
        wrong.ShouldBeEmpty();
    }

    [Fact]
    public void EveryShippedPresetSaysFactsThereAreAsStatesTheyHaveOrNone()
    {
        PresetCatalog.Shipped.Presets.ShouldNotBeEmpty();
        PresetCatalog.Shipped.Presets.SelectMany(p => p.Settings.Where(s => s.Value != OutfitFacts.None && !Known(new FactIs(s.Key, s.Value))).Select(s => $"{p.Id}: {s.Key}={s.Value}"))
            .ShouldBeEmpty();
    }

    [Fact]
    public void EveryOutfitAndSakrKeywordSayingAFactIsOneThosePatchersOfferAndSaysFactsThereAre()
    {
        var outfit = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var sakr = BuiltPatchers.Open("sakr", new TestModlist(GameRelease.Fallout4) { OffersMissing = true });

        foreach (var session in new[] { outfit, sakr })
        {
            var offered = session.Traits.Select(t => t.Info.Name).ToHashSet(StringComparer.Ordinal);
            session.Facts.ShouldNotBeEmpty();
            session.Facts.SelectMany(f => f.Traits).Where(t => !offered.Contains(t)).ShouldBeEmpty();
            session.Facts.SelectMany(f => f.When).Where(w => !Known(w)).Select(w => w.Fact).ShouldBeEmpty();
        }
    }

    [Fact]
    public void EverySakrKeywordSaysAFactSoTheOutfitViewAsksIt()
    {
        var sakr = BuiltPatchers.Open("sakr", new TestModlist(GameRelease.Fallout4) { OffersMissing = true });
        var saying = sakr.Facts.Where(f => !f.WriteOnly).SelectMany(f => f.Traits).ToHashSet(StringComparer.Ordinal);

        sakr.Traits.Select(t => t.Info.Name).Where(t => !saying.Contains(t)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("necklace", "ClothingNecklace")]
    [InlineData("ring", "ClothingRing")]
    public void NecklacesAndRingsAreTheirVanillaPieceAndAskNothingOfTheBody(string piece, string keyword)
    {
        var skyrim = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        skyrim.Keywords.AddNew(keyword);
        var session = BuiltPatchers.Open("vanilla", new TestModlist(GameRelease.SkyrimSE, skyrim));
        var map = new OutfitFactMap(session.Facts).For("female");
        var traits = session.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var installed = map.Entries.SelectMany(e => e.Traits).Where(traits.ContainsKey).ToHashSet(StringComparer.Ordinal);
        var said = new Dictionary<string, string> { ["piece"] = piece };

        map.Write(said, States(traits, installed, [])).OfType<ApplyTrait>().Select(a => a.Trait).ShouldBe([keyword]);
        map.Read(States(traits, installed, [keyword])).Answers["piece"].ShouldBe(piece);
        foreach (var fact in new[] { "top", "bottom", "skirt", "shoes", "legs", "cape", "assCurtain" })
        {
            OutfitFacts.Asked(OutfitFacts.Of(fact)!, said).ShouldBeFalse(fact);
        }
        OutfitFacts.Asked(OutfitFacts.Of("leather")!, said).ShouldBeTrue();
        OutfitFacts.Asked(OutfitFacts.Of("look")!, said).ShouldBeFalse();
    }

    [Theory]
    [InlineData("rich", "ClothingRich")]
    [InlineData("poor", "ClothingPoor")]
    public void WealthIsTheVanillaRichOrPoorKeywordOfAnyPiece(string wealth, string keyword)
    {
        var skyrim = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        skyrim.Keywords.AddNew(keyword);
        var session = BuiltPatchers.Open("vanilla", new TestModlist(GameRelease.SkyrimSE, skyrim));
        var map = new OutfitFactMap(session.Facts).For("female");
        var traits = session.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var installed = map.Entries.SelectMany(e => e.Traits).Where(traits.ContainsKey).ToHashSet(StringComparer.Ordinal);

        map.Write(new Dictionary<string, string> { ["wealth"] = wealth }, States(traits, installed, [])).OfType<ApplyTrait>().Select(a => a.Trait).ShouldBe([keyword]);
        map.Read(States(traits, installed, [keyword])).Answers["wealth"].ShouldBe(wealth);
        OutfitFacts.Asked(OutfitFacts.Of("wealth")!, new Dictionary<string, string> { ["piece"] = "ring" }).ShouldBeTrue();
    }

    [Fact]
    public void EveryVanillaKeywordSayingAPieceIsOneTheVanillaPatcherOffersInOneGameOrTheOther()
    {
        var named = BuiltPatchers.Open("vanilla", new TestModlist(GameRelease.SkyrimSE)).Facts.SelectMany(f => f.Traits).Distinct().ToList();
        var skyrim = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        var fallout = new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4);
        foreach (var id in named)
        {
            skyrim.Keywords.AddNew(id);
            fallout.Keywords.AddNew(id);
        }

        var offered = BuiltPatchers.Open("vanilla", new TestModlist(GameRelease.SkyrimSE, skyrim)).Traits
            .Concat(BuiltPatchers.Open("vanilla", new TestModlist(GameRelease.Fallout4, fallout)).Traits)
            .Select(t => t.Info.Name).ToHashSet(StringComparer.Ordinal);
        named.ShouldNotBeEmpty();
        named.Where(t => !offered.Contains(t)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("outfit", GameRelease.SkyrimSE, "female")]
    [InlineData("outfit", GameRelease.SkyrimSE, "male")]
    [InlineData("sakr", GameRelease.Fallout4, "female")]
    [InlineData("sakr", GameRelease.Fallout4, "male")]
    public void EveryStateOfferedReadsBackAsItselfOnceWritten(string patcher, GameRelease game, string sex)
    {
        var session = BuiltPatchers.Open(patcher, new TestModlist(game) { OffersMissing = true });
        var map = new OutfitFactMap(session.Facts).For(sex);
        var traits = session.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var installed = map.Entries.SelectMany(e => e.Traits).Where(traits.ContainsKey).ToHashSet(StringComparer.Ordinal);
        List<string> wrong = [];
        foreach (var fact in OutfitFacts.All.Where(f => f.Id != "sex"))
        {
            // asked as the first state that asks it, and as each other such state
            Dictionary<string, string>[] asking = fact.AskedWhen is { } when
                ? [.. when.SelectMany(w => w.States.Select(s => new Dictionary<string, string>(StringComparer.Ordinal) { [w.Fact] = s }))]
                : [new Dictionary<string, string>(StringComparer.Ordinal)];
            foreach (var (before, state) in asking.SelectMany(b => fact.States.Where(s => map.Readable(fact.Id, s, installed.Contains, b)).Select(s => (b, s))))
            {
                Dictionary<string, string> said = new(before, StringComparer.Ordinal) { [fact.Id] = state };
                var present = map.Write(said, States(traits, installed, [])).OfType<ApplyTrait>().Select(a => a.Trait).ToHashSet(StringComparer.Ordinal);
                var read = map.Read(States(traits, installed, present)).Answers.GetValueOrDefault(fact.Id);
                if (read != state)
                {
                    wrong.Add($"{string.Join(",", before.Select(b => $"{b.Key}={b.Value}"))} {fact.Id}={state} read {read ?? "nothing"}");
                }
            }
        }
        wrong.ShouldBeEmpty();
    }

    [Fact]
    public void AnAnswerTakesOffAKeywordThePluginGaveThatItContradicts()
    {
        var session = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var map = new OutfitFactMap(session.Facts).For("female");
        var traits = session.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var installed = map.Entries.SelectMany(e => e.Traits).Where(traits.ContainsKey).ToHashSet(StringComparer.Ordinal);
        // given by the plugin: present, never applied
        var states = States(traits, installed, []);
        var record = states["NoModesty"].Records;
        states["NoModesty"] = states["NoModesty"] with { PresentOn = record.ToHashSet() };

        var actions = map.Write(new Dictionary<string, string> { ["modesty"] = "noModestyTop" }, states);

        actions.ShouldContain(new RemoveTrait("NoModesty", record), "the plugin's NoModesty");
        actions.OfType<ApplyTrait>().Select(a => a.Trait).ShouldBe(["NoModestyTop"]);
    }

    [Fact]
    public void BikiniArmorAndNearlyNakedRuleOutWhatContradictsThemAndTakeItOff()
    {
        var session = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var map = new OutfitFactMap(session.Facts).For("female");
        var traits = session.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var installed = map.Entries.SelectMany(e => e.Traits).Where(traits.ContainsKey).ToHashSet(StringComparer.Ordinal);
        var top = OutfitFacts.Of("top")!;
        var bra = OutfitFacts.Of("bra")!;

        var actions = map.Write(new Dictionary<string, string> { ["look"] = "bikiniArmor" }, States(traits, installed, ["AND_ArmorTop", "AND_Bra"]));

        actions.OfType<RemoveTrait>().Select(r => r.Trait).ShouldContain("AND_ArmorTop");
        actions.OfType<RemoveTrait>().Select(r => r.Trait).ShouldNotContain("AND_Bra");
        actions.OfType<ApplyTrait>().Select(a => a.Trait).ShouldContain("SLA_ArmorHalfNakedBikini");
        OutfitFacts.Allowed(top, "covered", new Dictionary<string, string> { ["look"] = "bikiniArmor" }).ShouldBeFalse();
        OutfitFacts.Allowed(top, "noCover", new Dictionary<string, string> { ["look"] = "bikiniArmor" }).ShouldBeTrue();
        OutfitFacts.Allowed(bra, "bra", new Dictionary<string, string> { ["whole"] = "nearlyNaked" }).ShouldBeFalse();
        OutfitFacts.Allowed(bra, "pasties", new Dictionary<string, string> { ["whole"] = "nearlyNaked" }).ShouldBeTrue();
    }

    [Theory]
    [InlineData("hat", true)]
    [InlineData("helmet", false)]
    [InlineData("armorHands", false)]
    [InlineData("clothingBody", true)]
    public void AHatCanBeAHoodedCloakWithACapeAndARearCurtainButNotTheBodysOtherQuestions(string piece, bool cloak)
    {
        var said = new Dictionary<string, string> { ["piece"] = piece };
        var curtained = new Dictionary<string, string> { ["piece"] = piece, ["assCurtain"] = "curtain" };

        OutfitFacts.Asked(OutfitFacts.Of("cape")!, said).ShouldBe(cloak);
        OutfitFacts.Asked(OutfitFacts.Of("assCurtain")!, said).ShouldBe(cloak);
        OutfitFacts.Asked(OutfitFacts.Of("assFlashRisk")!, curtained).ShouldBe(cloak);
        OutfitFacts.Asked(OutfitFacts.Of("chestCurtain")!, said).ShouldBe(piece == "clothingBody");
        OutfitFacts.Asked(OutfitFacts.Of("top")!, said).ShouldBe(piece == "clothingBody");
    }

    [Fact]
    public void AMicroSkirtCoversNothingSoAsksNoFlashRiskAndTakesOffOneWritten()
    {
        var session = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var map = new OutfitFactMap(session.Facts).For("female");
        var traits = session.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var installed = map.Entries.SelectMany(e => e.Traits).Where(traits.ContainsKey).ToHashSet(StringComparer.Ordinal);
        var micro = new Dictionary<string, string> { ["skirt"] = "micro" };

        OutfitFacts.Asked(OutfitFacts.Of("pelvicFlashRisk")!, micro).ShouldBeFalse();
        OutfitFacts.Asked(OutfitFacts.Of("assFlashRisk")!, micro).ShouldBeFalse();
        OutfitFacts.Asked(OutfitFacts.Of("pelvicFlashRisk")!, new Dictionary<string, string> { ["skirt"] = "mini" }).ShouldBeTrue();
        var actions = map.Write(micro, States(traits, installed, ["AND_PelvicFlashRiskLow", "AND_AssFlashRiskLow"]));
        actions.OfType<ApplyTrait>().Select(a => a.Trait).ShouldContain("AND_Microskirt");
        actions.OfType<ApplyTrait>().Select(a => a.Trait).ShouldAllBe(t => !t.Contains("FlashRisk", StringComparison.Ordinal));
        actions.OfType<RemoveTrait>().Select(r => r.Trait).ShouldBe(["AND_PelvicFlashRiskLow", "AND_AssFlashRiskLow"], ignoreOrder: true);
    }

    [Fact]
    public void RevealingIsALookWritingEroticArmorAndOrfRevealing()
    {
        var session = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var map = new OutfitFactMap(session.Facts).For("female");
        var traits = session.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var installed = map.Entries.SelectMany(e => e.Traits).Where(traits.ContainsKey).ToHashSet(StringComparer.Ordinal);

        map.Write(new Dictionary<string, string> { ["look"] = "erotic" }, States(traits, installed, [])).OfType<ApplyTrait>().Select(a => a.Trait).ShouldBe(["EroticArmor", "ORF_Revealing"], ignoreOrder: true);
        var halfNaked = map.Write(new Dictionary<string, string> { ["look"] = "halfNaked" }, States(traits, installed, [])).OfType<ApplyTrait>().Select(a => a.Trait).ToList();
        halfNaked.ShouldBe(["SLA_ArmorHalfNaked"]);

        map.Read(States(traits, installed, ["SLA_ArmorHalfNakedBikini"])).Answers["look"].ShouldBe("bikiniArmor");
    }

    [Theory]
    [InlineData("female", "AND_EffectivelyNaked")]
    [InlineData("male", "AND_EffectivelyNaked_Male")]
    public void EffectivelyNakedIsAdvancedNudityDetectionsKeywordForAPieceItIgnores(string sex, string keyword)
    {
        var session = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var map = new OutfitFactMap(session.Facts).For(sex);
        var traits = session.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var installed = map.Entries.SelectMany(e => e.Traits).Where(traits.ContainsKey).ToHashSet(StringComparer.Ordinal);

        var actions = map.Write(new Dictionary<string, string> { ["whole"] = "effectivelyNaked" }, States(traits, installed, []));

        actions.OfType<ApplyTrait>().Select(a => a.Trait).ShouldBe([keyword]);
        map.Read(States(traits, installed, [keyword])).Answers["whole"].ShouldBe("effectivelyNaked");
    }

    [Theory]
    [InlineData("opaque", "AND_Thong")]
    [InlineData("high", "AND_ThongT_High")]
    public void AGStringIsAdvancedNudityDetectionsThongGradedBySeeThrough(string sheer, string thong)
    {
        var session = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var map = new OutfitFactMap(session.Facts).For("female");
        var traits = session.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var installed = map.Entries.SelectMany(e => e.Traits).Where(traits.ContainsKey).ToHashSet(StringComparer.Ordinal);

        var actions = map.Write(new Dictionary<string, string> { ["panties"] = "gString", ["pantiesSheer"] = sheer }, States(traits, installed, []));

        actions.OfType<ApplyTrait>().Select(a => a.Trait).ShouldBe([thong, "SLA_ThongGstring", "SLA_ArmorPartBottom"], ignoreOrder: true);
        map.Read(States(traits, installed, ["SLA_ThongGstring"])).Answers["panties"].ShouldBe("gString");
    }

    [Theory]
    [InlineData("skirt", "long", "bottom", "noCover", "AND_ArmorBottom_NoCover")]
    [InlineData("whole", "nearlyNaked", "skirt", "long", "SLA_FullSkirt")]
    [InlineData("whole", "coversAll", "top", "noCover", "AND_ArmorTop_NoCover")]
    public void AnAnswerAddingAKeywordContradictingAnotherIsRuledOutAndTakenOff(string fact, string state, string other, string ruledOut, string held)
    {
        var session = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var map = new OutfitFactMap(session.Facts).For("female");
        var traits = session.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var installed = map.Entries.SelectMany(e => e.Traits).Where(traits.ContainsKey).ToHashSet(StringComparer.Ordinal);
        var said = new Dictionary<string, string> { [fact] = state };

        var actions = map.Write(said, States(traits, installed, [held]));

        OutfitFacts.Allowed(OutfitFacts.Of(other)!, ruledOut, said).ShouldBeFalse();
        actions.OfType<RemoveTrait>().Select(r => r.Trait).ShouldContain(held);
    }

    [Theory]
    [InlineData("bra", "bikini", null, null, "SLA_ArmorPartTop")]
    [InlineData("panties", "thong", null, null, "SLA_ArmorPartBottom")]
    [InlineData("bottom", "shorts", "top", "noCover", "SLA_ArmorPartBottom")]
    [InlineData("bra", "bikini", "panties", "thong", null)]
    [InlineData("top", "covered", "bottom", "pants", null)]
    [InlineData("look", "bikiniArmor", "panties", "thong", null)]
    [InlineData("whole", "coversAll", "skirt", "long", null)]
    [InlineData("assCurtain", "curtain", "cape", "full", null)]
    [InlineData("bra", "bra", "assCurtain", "curtain", "SLA_ArmorPartTop")]
    public void APieceOfOneHalfAloneIsSexLabArousedsPartOfThatHalf(string fact, string state, string? other, string? otherState, string? part)
    {
        var (map, traits, installed) = Female();
        var said = new Dictionary<string, string> { [fact] = state };
        if (other is not null)
        {
            said[other] = otherState!;
        }

        var applied = map.Write(said, States(traits, installed, [])).OfType<ApplyTrait>().Select(a => a.Trait).Where(t => t.StartsWith("SLA_ArmorPart", StringComparison.Ordinal));

        applied.ShouldBe(part is null ? [] : [part]);
    }

    [Fact]
    public void UnderwearAnsweredOnABraTakesOffItsTopPartAndAddsNoBottomPart()
    {
        var (map, traits, installed) = Female();

        var actions = map.Write(new Dictionary<string, string> { ["panties"] = "thong" }, States(traits, installed, ["SLA_Brabikini", "AND_Bra", "SLA_ArmorPartTop"]));

        actions.OfType<RemoveTrait>().Select(r => r.Trait).ShouldContain("SLA_ArmorPartTop");
        actions.OfType<ApplyTrait>().Select(a => a.Trait).ShouldNotContain("SLA_ArmorPartBottom");
    }

    [Fact]
    public void APartKeywordAloneSaysNoGarment()
    {
        var (map, traits, installed) = Female();

        var answers = map.Read(States(traits, installed, ["SLA_ArmorPartBottom"])).Answers;

        answers.ShouldNotContainKey("bottom");
        answers.ShouldNotContainKey("panties");
    }

    // the outfit patcher's women's map with every catalogued keyword offered
    private static (OutfitFactMap Map, Dictionary<string, Contract.ITrait> Traits, HashSet<string> Installed) Female()
    {
        var session = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var map = new OutfitFactMap(session.Facts).For("female");
        var traits = session.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        return (map, traits, map.Entries.SelectMany(e => e.Traits).Where(traits.ContainsKey).ToHashSet(StringComparer.Ordinal));
    }

    [Fact]
    public void ALongSkirtCoversAsABottomForAdvancedNudityDetection()
    {
        var session = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var map = new OutfitFactMap(session.Facts).For("female");
        var traits = session.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var installed = map.Entries.SelectMany(e => e.Traits).Where(traits.ContainsKey).ToHashSet(StringComparer.Ordinal);

        var actions = map.Write(new Dictionary<string, string> { ["skirt"] = "long" }, States(traits, installed, ["AND_ArmorBottom_NoCover"]));

        actions.OfType<ApplyTrait>().Select(a => a.Trait).ShouldContain("AND_ArmorBottom");
        actions.OfType<ApplyTrait>().Select(a => a.Trait).ShouldNotContain("AND_ArmorBottom_NoCover");
    }

    [Fact]
    public void ACoveredAreaReadsAsThatAreaAloneAndCoveringAllTakesOffTheCurtains()
    {
        var session = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var map = new OutfitFactMap(session.Facts).For("female");
        var traits = session.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var installed = map.Entries.SelectMany(e => e.Traits).Where(traits.ContainsKey).ToHashSet(StringComparer.Ordinal);

        var read = map.Read(States(traits, installed, ["CoveredNipples"])).Answers;
        read.GetValueOrDefault("nipples").ShouldBe("covered");
        read.ShouldNotContainKey("whole");

        var actions = map.Write(new Dictionary<string, string> { ["whole"] = "coversAll" }, States(traits, installed, ["AND_ChestCurtain"]));
        actions.OfType<RemoveTrait>().Select(r => r.Trait).ShouldBe(["AND_ChestCurtain"]);
        actions.OfType<ApplyTrait>().Select(a => a.Trait).ShouldContain("CoveredNipples");
    }

    [Fact]
    public void FitSleevesLookTightsAndLeatherWriteEachVocabularysKeywords()
    {
        var skyrim = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var sky = new OutfitFactMap(skyrim.Facts).For("female");
        var skyTraits = skyrim.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var skyInstalled = sky.Entries.SelectMany(e => e.Traits).Where(skyTraits.ContainsKey).ToHashSet(StringComparer.Ordinal);
        static IEnumerable<string> Applied(OutfitFactMap map, Dictionary<string, Contract.ITrait> traits, HashSet<string> installed, Dictionary<string, string> said) =>
            map.Write(said, States(traits, installed, [])).OfType<ApplyTrait>().Select(a => a.Trait);

        Applied(sky, skyTraits, skyInstalled, new() { ["look"] = "spandex" }).ShouldBe(["SLA_ArmorSpendex", "ORF_Tight"], ignoreOrder: true);
        Applied(sky, skyTraits, skyInstalled, new() { ["look"] = "rubber" }).ShouldBe(["SLA_ArmorRubber"]);
        Applied(sky, skyTraits, skyInstalled, new() { ["leather"] = "leather" }).ShouldBe(["ORF_Leather"]);
        sky.ReadsAs("legs", "tights", skyInstalled.Contains, new Dictionary<string, string>()).ShouldBe("stockings");

        var fallout = BuiltPatchers.Open("sakr", new TestModlist(GameRelease.Fallout4) { OffersMissing = true });
        var fo = new OutfitFactMap(fallout.Facts).For("female");
        var foTraits = fallout.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var foInstalled = fo.Entries.SelectMany(e => e.Traits).Where(foTraits.ContainsKey).ToHashSet(StringComparer.Ordinal);

        Applied(fo, foTraits, foInstalled, new() { ["top"] = "covered", ["topTight"] = "tight", ["sleeves"] = "sleeveless" })
            .ShouldBe(["sakr_kwd_topFull", "sakr_kwd_topTagTight", "sakr_kwd_topTagTankTop"], ignoreOrder: true);
        Applied(fo, foTraits, foInstalled, new() { ["bottom"] = "pants", ["bottomTight"] = "tight" }).ShouldContain("sakr_kwd_pantsTagTight");
    }

    [Theory]
    [InlineData("SLA_FullSkirt", "long")]
    [InlineData("SLA_MiniSkirt,ORF_ShortSkirt,AND_Miniskirt,AND_Miniskirt_Male", "short")]
    public void AnAnswerReadsBackSyncedWhereMenHaveNoneOfItOrTheSame(string keywords, string skirt)
    {
        var session = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var map = new OutfitFactMap(session.Facts);
        var traits = session.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var installed = map.Entries.SelectMany(e => e.Traits).Where(traits.ContainsKey).ToHashSet(StringComparer.Ordinal);

        var (reading, _, _) = map.ReadBoth(States(traits, installed, [.. keywords.Split(',')]));

        reading.Answers.GetValueOrDefault("skirt").ShouldBe(skirt);
        reading.Mixed.ShouldNotContain("skirt");
    }

    [Fact]
    public void AShortSkirtIsAnAnddMiniskirtAtLowRiskAndALongOneCoversAsABottomWithoutReadingAsOne()
    {
        var session = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var map = new OutfitFactMap(session.Facts).For("female");
        var traits = session.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var installed = map.Entries.SelectMany(e => e.Traits).Where(traits.ContainsKey).ToHashSet(StringComparer.Ordinal);

        var shortSkirt = map.Write(new Dictionary<string, string> { ["skirt"] = "short" }, States(traits, installed, [])).OfType<ApplyTrait>().Select(a => a.Trait).ToList();
        shortSkirt.ShouldBe(["AND_Miniskirt", "SLA_MiniSkirt", "SLA_ArmorPartBottom", "ORF_ShortSkirt", "AND_PelvicFlashRiskLow", "AND_AssFlashRiskLow"], ignoreOrder: true);

        var toMini = map.Write(new Dictionary<string, string> { ["skirt"] = "mini" }, States(traits, installed, [.. shortSkirt]));
        toMini.OfType<RemoveTrait>().Select(r => r.Trait).ShouldBe(["AND_PelvicFlashRiskLow", "AND_AssFlashRiskLow"], ignoreOrder: true);
        toMini.OfType<ApplyTrait>().Select(a => a.Trait).ShouldBe(["AND_PelvicFlashRisk", "AND_AssFlashRisk"], ignoreOrder: true);

        var longSkirt = map.Write(new Dictionary<string, string> { ["skirt"] = "long" }, States(traits, installed, [])).OfType<ApplyTrait>().Select(a => a.Trait).ToList();
        longSkirt.ShouldBe(["SLA_FullSkirt", "SLA_ArmorPartBottom", "AND_ArmorBottom"], ignoreOrder: true);
        var read = map.Read(States(traits, installed, [.. longSkirt])).Answers;
        read.GetValueOrDefault("skirt").ShouldBe("long");
        read.ShouldNotContainKey("bottom");
    }

    [Fact]
    public void AShortSkirtTakesOffTheCurtainsItIs()
    {
        var session = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var map = new OutfitFactMap(session.Facts).For("female");
        var traits = session.Traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);
        var installed = map.Entries.SelectMany(e => e.Traits).Where(traits.ContainsKey).ToHashSet(StringComparer.Ordinal);

        var actions = map.Write(new Dictionary<string, string> { ["skirt"] = "short" }, States(traits, installed, ["AND_PelvicCurtain", "SLA_PelvicCurtain"]));

        actions.OfType<RemoveTrait>().Select(r => r.Trait).ShouldBe(["AND_PelvicCurtain", "SLA_PelvicCurtain"], ignoreOrder: true);
        actions.OfType<ApplyTrait>().Select(a => a.Trait).ShouldContain("AND_Miniskirt");
    }

    [Fact]
    public void ModestyAnimationsAreForWomenAlone()
    {
        var session = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var map = new OutfitFactMap(session.Facts);

        map.For("male").Entries.ShouldNotContain(e => e.When.Any(w => w.Fact == "modesty"));
        map.For("female").Entries.ShouldContain(e => e.When.Any(w => w.Fact == "modesty"));
    }

    private static Dictionary<string, TraitState> States(Dictionary<string, Contract.ITrait> traits, HashSet<string> installed, HashSet<string> present)
    {
        var record = new FormKey(ModKey.FromFileName("Armory.esp"), 1);
        var manifest = new Contract.PatcherManifest("p", "p", new Version(1, 0), Contract.HostContract.Version);
        HashSet<FormKey> on = [record];
        HashSet<FormKey> off = [];
        return installed.ToDictionary(t => t, t => new TraitState(new SessionTrait(t, manifest, traits[t]), [record], present.Contains(t) ? on : off, present.Contains(t) ? on : off, off), StringComparer.Ordinal);
    }

    private static bool Known(FactIs said) => OutfitFacts.Of(said.Fact) is { } fact && said.States.All(s => s == OutfitFacts.None || fact.States.Contains(s));
}
