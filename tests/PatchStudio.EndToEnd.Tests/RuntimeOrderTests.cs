// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

public sealed class RuntimeOrderTests
{
    [Fact]
    public void KidSeesTheProjectsSlotsAndFieldsAndSkyPatcherSeesWhatKidAdded()
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        plate.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.HeavyArmor, FirstPersonFlags = BipedObjectFlag.Body };
        game.Files("Kid", "Armory_KID.ini", "Keyword = ArmorHeavy|Armor|NONE|32|100\nKeyword = PS_Rated|Armor|NONE|AR(60)|100\n");
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher/armor/a.ini", "filterByKeywords=ArmorHeavy:bipedSlotsToAdd=22\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        var armor = session.Records.Kind("Armor");
        var context = session.Contexts(armor, session.Records.Catalog(armor).Records).Single(c => c.FormKey == plate.FormKey);
        IReadOnlyList<int> Slots() => [.. session.SlotsListed(armor)[plate.FormKey]!.Order()];
        var heavy = new Edit(plate.FormKey, new AddKeyword(new KeywordForm(game.Keyword("ArmorHeavy"))));
        var rated = new Edit(plate.FormKey, new AddKeyword(new RuntimeKeyword("PS_Rated")));

        session.Baseline(context).Select(e => e.Edit).ShouldBe([heavy, new Edit(plate.FormKey, new AddBipedSlot(52))]);
        session.Baseline(context).Select(e => e.Origin).ShouldBe(
        [
            new RuntimeOrigin("Keyword Item Distributor (KID)", new RuleSource("Armory_KID.ini", 1), "Kid"),
            new RuntimeOrigin("SkyPatcher", new RuleSource("SKSE/Plugins/SkyPatcher/armor/a.ini", 1), "SkyPatcher"),
        ]);
        Slots().ShouldBe([32, 52]);
        var heavyTrait = TraitStates.For(session.Patchers, session.Replay, [context], session.Modlist, session.Baseline, TestContext.Current.CancellationToken).Single(s => s.Trait.QualifiedName == "vanilla:ArmorHeavy");
        heavyTrait.GivenBy.ShouldBe([new RuntimeOrigin("Keyword Item Distributor (KID)", new RuleSource("Armory_KID.ini", 1), "Kid")]);
        var layers = session.Layers(plate.FormKey, "Edits").Layers;
        layers.Select(l => l.Name).ShouldBe(["Keyword Item Distributor (KID)", "SkyPatcher"]);
        var kid = layers[0].Record.ShouldBeAssignableTo<IArmorGetter>()!;
        kid.Keywords!.Select(k => k.FormKey).ShouldContain(game.Keyword("ArmorHeavy"));
        kid.BodyTemplate!.FirstPersonFlags.ShouldBe(BipedObjectFlag.Body);
        var skyPatcher = layers[1].Record.ShouldBeAssignableTo<IArmorGetter>()!;
        skyPatcher.Keywords!.Select(k => k.FormKey).ShouldContain(game.Keyword("ArmorHeavy"));
        skyPatcher.BodyTemplate!.FirstPersonFlags.ShouldBe(BipedObjectFlag.Body | (BipedObjectFlag)BipedSlotFlags.Of([52]));

        session.Do([new AddRule(new Edit(plate.FormKey, new RemoveBipedSlot(32))), new AddRule(new Edit(plate.FormKey, new SetField(RecordField.ArmorRating, 60)))]);
        session.Baseline(context).Select(e => e.Edit).ShouldBe([rated]);
        Slots().ShouldBeEmpty();

        session.Undo();
        session.Baseline(context).Select(e => e.Edit).ShouldBe([heavy, new Edit(plate.FormKey, new AddBipedSlot(52))]);
        Slots().ShouldBe([32, 52]);
    }

    [Fact]
    public void WhatKidMayGiveMakesTheSkyPatcherRulesThatTestItPossibleAndNeitherAppliesOne()
    {
        using var game = new SkyrimMo2("Lucky", "Sure");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        plate.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.HeavyArmor, FirstPersonFlags = BipedObjectFlag.Body };
        game.Files("Kid", "Armory_KID.ini", "Keyword = Lucky|Armor|NONE|NONE|25\nKeyword = Sure|Armor|NONE|NONE|100\n");
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher/armor/a.ini",
            "filterByKeywords=Lucky:keywordsToAdd=IfLucky\nfilterByKeywordsExcluded=Lucky:keywordsToAdd=IfNot\nfilterByKeywords=Sure:bipedSlotsToAdd=22\nfilterByKeywordsExcluded=Sure:bipedSlotsToAdd=23\n"
                .Replace("IfLucky", $"Skyrim.esm|{game.Keyword("Lucky").ID:X}", StringComparison.Ordinal).Replace("IfNot", $"Skyrim.esm|{game.Keyword("Sure").ID:X}", StringComparison.Ordinal));
        var session = SkyrimMo2.Open(game.Write(), Project.Of([]));
        var armor = session.Records.Kind("Armor");
        var records = session.Records.Catalog(armor).Records;
        var context = session.Contexts(armor, records).Single();

        var rules = session.Rules(context).Where(r => r.Framework == "SkyPatcher").Select(r => (r.Source!.Line, r.Decided, r.Roll?.Percent)).ToList();
        rules.ShouldBe([(1, false, 100), (2, false, 100), (3, true, null)]);
        session.Baseline(context).Where(e => e.Origin is RuntimeOrigin { Framework: "SkyPatcher" }).Select(e => e.Edit.Change).ShouldBe([new AddBipedSlot(52)]);
        var facts = session.FactsOn(armor, records, TestContext.Current.CancellationToken);
        facts.Keywords[plate.FormKey].ShouldBe(["Sure"]);
        facts.Possible!.Keywords[plate.FormKey].ShouldBe(["Lucky"]);
        facts.Possible.Frameworks.ShouldBeEmpty();
    }
}
