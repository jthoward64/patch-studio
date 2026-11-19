// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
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

    [Fact]
    public void ARobCoLineAddingAnImmersiveAnimationFrameworkKeywordShowsAsItsTraitAndIsTakenInAsIt()
    {
        using var tree = new TempTree();
        tree.Dir("game/Data");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        var iaf = new Fallout4Mod(ModKey.FromFileName("ImmersiveAnimationFramework.esp"), Fallout4Release.Fallout4);
        var nuka = iaf.Keywords.AddNew("IAF_Nuka_Keyword");
        iaf.WriteToBinary(tree.Path("game/Data/ImmersiveAnimationFramework.esp"), new BinaryWriteParameters { LowerRangeDisallowedHandler = new NoCheckIfLowerRangeDisallowed() });
        var drinks = new Fallout4Mod(ModKey.FromFileName("Drinks.esp"), Fallout4Release.Fallout4);
        var cola = drinks.Ingestibles.AddNew("NukaColaWild");
        drinks.WriteToBinary(tree.Path("game/Data/Drinks.esp"));
        tree.File("game/Data/F4SE/Plugins/RobCo_Patcher.ini", "[Patcher]\niEnableIngestiblePatching=1\n");
        tree.File("game/Data/F4SE/Plugins/RobCo_Patcher/ingestible/IAF/Drinks.esp.ini", $"filterByAlchs=Drinks.esp|{cola.FormKey.ID:X}:keywordsToAdd=ImmersiveAnimationFramework.esp|{nuka.FormKey.ID:X}\n");
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*ImmersiveAnimationFramework.esp\n*Drinks.esp\n")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), BuiltPatchers.All);

        var replay = session.Do(session.ImportActions([.. session.RuleFiles()]));

        replay.Traits[cola.FormKey].Keys.ShouldBe(["packs:IAF_Nuka_Keyword"]);
        replay.Edits.Select(e => e.Edit).ShouldBe([new Edit(cola.FormKey, new AddKeyword(new KeywordForm(nuka.FormKey)))]);
    }
}
