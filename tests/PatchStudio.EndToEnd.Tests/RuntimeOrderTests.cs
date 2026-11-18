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
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        var armor = session.Records.Kinds.Single(k => k.Name == "Armor");
        var context = session.Contexts(armor, session.Records.Catalog(armor).Records).Single(c => c.FormKey == plate.FormKey);
        IReadOnlyList<int> Slots() => [.. session.EffectiveSlots(armor, session.Records.Catalog(armor).Records)[plate.FormKey]!.Order()];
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
        var layers = session.Layers(plate.FormKey, "Edits");
        layers.Select(l => l.Name).ShouldBe(["Keyword Item Distributor (KID)", "SkyPatcher"]);
        var kid = layers[0].Record.ShouldBeAssignableTo<IArmorGetter>()!;
        kid.Keywords!.Select(k => k.FormKey).ShouldContain(game.Keyword("ArmorHeavy"));
        kid.BodyTemplate!.FirstPersonFlags.ShouldBe(BipedObjectFlag.Body);
        var skyPatcher = layers[1].Record.ShouldBeAssignableTo<IArmorGetter>()!;
        skyPatcher.Keywords!.Select(k => k.FormKey).ShouldContain(game.Keyword("ArmorHeavy"));
        skyPatcher.BodyTemplate!.FirstPersonFlags.ShouldBe(BipedObjectFlag.Body | (BipedObjectFlag)BipedSlotFlags.Of([52]));

        session.Do([new AddManualEdit(new Edit(plate.FormKey, new RemoveBipedSlot(32))), new AddManualEdit(new Edit(plate.FormKey, new SetField(RecordField.ArmorRating, 60)))]);
        session.Baseline(context).Select(e => e.Edit).ShouldBe([rated]);
        Slots().ShouldBeEmpty();

        session.Undo();
        session.Baseline(context).Select(e => e.Edit).ShouldBe([heavy, new Edit(plate.FormKey, new AddBipedSlot(52))]);
        Slots().ShouldBe([32, 52]);
    }
}
