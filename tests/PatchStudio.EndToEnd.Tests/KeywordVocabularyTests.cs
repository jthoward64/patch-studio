// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

public sealed class KeywordVocabularyTests
{
    [Fact]
    public void AKidLineAddingABoobiesKeywordShowsAsItsTraitAndIsTakenInAsIt()
    {
        using var game = new SkyrimMo2();
        game.Plugin(ModKey.FromFileName("BOOBIES_ImmersiveIcons.esp"));
        var spear = game.Mod("Armory").Weapons.AddNew("IronSpear");
        spear.Name = "Iron Spear";
        game.Files("BOOBIES", "BOOBIES_GENERAL_WEAPONS_KID.ini", "Keyword = BoobiesWeapTypeSpear|Weapon|*Spear\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        var weapon = session.Records.Kind("Weapon");
        var context = session.Contexts(weapon, session.Records.Catalog(weapon).Records).Single();

        var state = TraitStates.For(session.Patchers, session.Replay, [context], session.Modlist, session.Baseline, TestContext.Current.CancellationToken)
            .Single(s => s.Trait.QualifiedName == "packs:BoobiesWeapTypeSpear");
        var replay = session.Do(session.ImportActions([.. session.RuleFiles()]));

        state.PresentOn.ShouldBe([spear.FormKey]);
        state.GivenBy.ShouldNotBeNull().ShouldHaveSingleItem().Framework.ShouldBe("Keyword Item Distributor (KID)");
        replay.Traits[spear.FormKey].Keys.ShouldBe(["packs:BoobiesWeapTypeSpear"]);
        replay.Edits.Select(e => e.Edit).ShouldBe([new Edit(spear.FormKey, new AddKeyword(new RuntimeKeyword("BoobiesWeapTypeSpear")))]);
    }

    [Fact]
    public void AKidLineGivingKcfsKeywordByFormShowsAsItsWeaponTypeWhereAnotherModsKeywordWinsTheEditorId()
    {
        using var game = new SkyrimMo2();
        var kcf = game.Plugin(ModKey.FromFileName("kcf.esm")).Keywords.AddNew("WeapTypeSpear");
        game.Mod("SkyrimSpearMechanic").Keywords.AddNew("WeapTypeSpear");
        var spear = game.Mod("Armory").Weapons.AddNew("IronSpear");
        spear.Name = "Iron Spear";
        game.Files("KCF Rules", "kcf_KID.ini", $"Keyword = 0x{kcf.FormKey.ID:X}~kcf.esm|Weapon|*Spear\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));

        var replay = session.Do(session.ImportActions([.. session.RuleFiles()]));

        replay.Traits[spear.FormKey].Keys.ShouldBe(["packs:WeapTypeSpear"]);
        replay.Edits.Select(e => e.Edit).ShouldBe([new Edit(spear.FormKey, new AddKeyword(new KeywordForm(kcf.FormKey)))]);
    }

    [Fact]
    public void EatingAnimationsKidLinesForAFoodShowAsItsFoodGivenByEachLine()
    {
        using var game = new SkyrimMo2();
        game.Plugin(ModKey.FromFileName("TaberuAnimation.esp"));
        var ale = game.Mod("Brewery").Ingestibles.AddNew("BreweryAle");
        game.Files("Tweaks", "SKSE/Plugins/po3_Tweaks.dll", "");
        game.Files("EAS Patch", "EAS_Brewery_KID.ini", "Keyword = EASKID_All|Potion|BreweryAle\nKeyword = EASKID_Group01|Potion|BreweryAle\nKeyword = EASkey_Ale|Potion|BreweryAle\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        var ingestible = session.Records.Kind("Ingestible");
        var context = session.Contexts(ingestible, session.Records.Catalog(ingestible).Records).Single();

        var states = TraitStates.For(session.Patchers, session.Replay, [context], session.Modlist, session.Baseline, TestContext.Current.CancellationToken)
            .Where(s => s.Trait.Trait.Info.Group == "EAS" && s.Present > 0).ToList();

        var state = states.ShouldHaveSingleItem();
        state.Trait.QualifiedName.ShouldBe("packs:EASkey_Ale");
        state.PresentOn.ShouldBe([ale.FormKey]);
        state.GivenBy.ShouldNotBeNull().Select(o => o.Rule.Line).ShouldBe([1, 2, 3], ignoreOrder: true);
    }
}
