// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

public sealed class Fallout4ExportTests
{
    [Fact]
    public void ATraitOnAGameFolderModlistExportsToAPluginTheGameCanLoad()
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var armorType = master.Keywords.AddNew("ObjectTypeArmor");
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        var mod = new Fallout4Mod(ModKey.FromFileName("Outfitter.esp"), Fallout4Release.Fallout4);
        var coat = mod.Armors.AddNew("FieldCoat");
        coat.Name = "Field Coat";
        mod.WriteToBinary(tree.Path("game/Data/Outfitter.esp"));
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Outfitter.esp\n")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), BuiltPatchers.All);
        var armor = session.Records.Kind("Armor");
        session.Contexts(armor, session.Records.Catalog(armor).Records);

        var replay = session.Do([new ApplyTrait("vanilla:ObjectTypeArmor", [coat.FormKey])]);
        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Out", zip: false);

        replay.Problems.ShouldBeEmpty();
        result.Problems.ShouldBeEmpty();
        result.Files.ShouldBe(["Out.esp", "meta.ini"]);
        using var written = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        var exported = written.Armors.ShouldHaveSingleItem();
        exported.FormKey.ShouldBe(coat.FormKey);
        exported.Keywords!.Select(k => k.FormKey).ShouldBe([armorType.FormKey]);
    }

    [Fact]
    public void SlotsExportedToRobCoReadBackAsTheSameSlotsOnceInstalled()
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var vest = master.Armors.AddNew("Vest");
        vest.BipedBodyTemplate = new BipedBodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([33]) };
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        tree.File("game/Data/F4SE/Plugins/RobCo_Patcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "")));
        var session = Open(modlist);
        session.Do([new AddRule(new Edit(vest.FormKey, new AddBipedSlot(41))), new AddRule(new Edit(vest.FormKey, new RemoveBipedSlot(33)))]);
        session.ChooseFormat(new EditType(nameof(AddBipedSlot), "Armor"), "robco");
        session.ChooseFormat(new EditType(nameof(RemoveBipedSlot), "Armor"), "robco");
        const string Path = "F4SE/Plugins/RobCo_Patcher/armor/Manual/Fallout4.esm.ini";

        var result = ExportRun.Write(session, ExportFormat.PatcherConfig, tree.Path("out"), "Out", zip: false);
        result.Problems.ShouldBeEmpty();
        tree.Lines($"out/{Path}").ShouldContain($"filterByArmors=Fallout4.esm|{vest.FormKey.ID:X}:bipedSlotsToAdd=11:bipedSlotsToRemove=3");
        tree.File($"game/Data/{Path}", File.ReadAllText(tree.Path($"out/{Path}")));
        var installed = Open(modlist);
        var armor = installed.Records.Kind("Armor");

        installed.SlotsListed(armor)[vest.FormKey]!.ShouldBe([41]);
    }

    [Fact]
    public void AnEcoAmmoConversionOnAnAmmunitionFillsEcosPremadeAndTurnsItsRecipeOnInThePlugin()
    {
        using var tree = new TempTree();
        var (session, rounds, npcRounds, _, _) = Eco(tree);

        var replay = session.Do([new ApplyTrait(Conversion, [rounds])]);
        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Out", zip: false);

        replay.Problems.ShouldBeEmpty();
        result.Problems.ShouldBeEmpty();
        using var written = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        written.Ammunitions.ShouldBeEmpty();
        written.ObjectModifications.ShouldHaveSingleItem().Name!.String.ShouldBe("AC: .455 Conversion");
        FormProperties(written).ShouldBe([(Weapon.Property.Ammo, rounds), (Weapon.Property.NPCAmmoList, npcRounds)], ignoreOrder: true);
        written.Globals.ShouldHaveSingleItem().ShouldBeAssignableTo<IGlobalFloatGetter>()!.Data.ShouldBe(1f);
    }

    [Fact]
    public void AnEcoAmmoConversionOnASecondAmmunitionPointsThePremadeAtItInsteadOfAddingASecondAmmo()
    {
        using var tree = new TempTree();
        var (session, rounds, _, hollowPoints, npcHollowPoints) = Eco(tree);

        session.Do([new ApplyTrait(Conversion, [rounds])]).Problems.ShouldBeEmpty();
        session.Do([new ApplyTrait(Conversion, [hollowPoints])]).Problems.ShouldBeEmpty();
        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        using var written = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        FormProperties(written).ShouldBe([(Weapon.Property.Ammo, hollowPoints), (Weapon.Property.NPCAmmoList, npcHollowPoints)], ignoreOrder: true);
    }

    [Fact]
    public void AFilteredRuleExportedToRobCoAsARuleReachesAnArmorAModAddsLater()
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var light = master.Keywords.AddNew("ArmorTypeLight").FormKey;
        var vendor = master.Keywords.AddNew("VendorItemArmor").FormKey;
        var vest = master.Armors.AddNew("Vest");
        vest.Keywords = [new FormLink<IKeywordGetter>(light)];
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        tree.File("game/Data/F4SE/Plugins/RobCo_Patcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var plugins = tree.File("plugins.txt", "");
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), plugins));
        var session = Open(modlist);
        session.Do([new AddRule(new Rule(new AllOf([new RecordTypeIs("Armor"), new HasKeyword(new KeywordForm(light))]), [new AddKeyword(new KeywordForm(vendor))]))]);
        session.ChooseFormat(new EditType(nameof(AddKeyword), "Armor"), "robco");
        const string Path = "F4SE/Plugins/RobCo_Patcher/armor/Manual/Rules.ini";

        var result = ExportRun.Write(session, ExportFormat.PatcherConfig, tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        tree.Lines($"out/{Path}").ShouldContain($"filterByKeywords=Fallout4.esm|{light.ID:X}:keywordsToAdd=Fallout4.esm|{vendor.ID:X}");
        tree.File($"game/Data/{Path}", File.ReadAllText(tree.Path($"out/{Path}")));
        var later = new Fallout4Mod(ModKey.FromFileName("Later.esp"), Fallout4Release.Fallout4);
        var coat = later.Armors.AddNew("Coat");
        coat.Keywords = [new FormLink<IKeywordGetter>(light)];
        var robe = later.Armors.AddNew("Robe");
        later.WriteToBinary(tree.Path("game/Data/Later.esp"));
        tree.File("plugins.txt", "*Later.esp\n");
        var installed = Open(modlist);
        var armor = installed.Records.Kind("Armor");
        var given = installed.Contexts(armor, installed.Records.Catalog(armor).Records)
            .ToDictionary(c => c.FormKey, c => installed.Baseline(c).Select(e => e.Edit.Change).ToList());

        given[vest.FormKey].ShouldBe([new AddKeyword(new KeywordForm(vendor))]);
        given[coat.FormKey].ShouldBe([new AddKeyword(new KeywordForm(vendor))]);
        given[robe.FormKey].ShouldBeEmpty();
    }

    [Fact]
    public void ASlotRuleExportsToRobCoAsOneLineButOneAlsoTestingKeywordsGoesRecordByRecordAsRobCoWouldEitherOfThem()
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var light = master.Keywords.AddNew("ArmorTypeLight").FormKey;
        var vendor = master.Keywords.AddNew("VendorItemArmor").FormKey;
        var chest = master.Keywords.AddNew("ArmorBodyPartChest").FormKey;
        var vest = master.Armors.AddNew("Vest");
        vest.BipedBodyTemplate = new BipedBodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([33]) };
        vest.Keywords = [new FormLink<IKeywordGetter>(light)];
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        tree.File("game/Data/F4SE/Plugins/RobCo_Patcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var plugins = tree.File("plugins.txt", "");
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), plugins));
        var session = Open(modlist);
        var slot = new AnyOf([new HasBipedSlot(33)]);
        session.Do(
        [
            new AddRule(new Rule(new AllOf([new RecordTypeIs("Armor"), slot]), [new AddKeyword(new KeywordForm(vendor))])),
            new AddRule(new Rule(new AllOf([new RecordTypeIs("Armor"), new HasKeyword(new KeywordForm(light)), slot]), [new AddKeyword(new KeywordForm(chest))])),
        ]);
        session.ChooseFormat(new EditType(nameof(AddKeyword), "Armor"), "robco");
        const string Path = "F4SE/Plugins/RobCo_Patcher/armor/Manual/Rules.ini";

        var plan = session.Plan(ExportFormat.PatcherConfig);
        var result = ExportRun.Write(session, ExportFormat.PatcherConfig, tree.Path("out"), "Out", zip: false);

        plan.Rules.ShouldHaveSingleItem().Rule.Changes.ShouldBe([new AddKeyword(new KeywordForm(vendor))]);
        plan.Notes.ShouldHaveSingleItem();
        tree.Lines($"out/{Path}").ShouldContain($"filterByBipedSlotsOr=3:keywordsToAdd=Fallout4.esm|{vendor.ID:X}");
        tree.File($"game/Data/{Path}", File.ReadAllText(tree.Path($"out/{Path}")));
        var later = new Fallout4Mod(ModKey.FromFileName("Later.esp"), Fallout4Release.Fallout4);
        var coat = later.Armors.AddNew("Coat");
        coat.BipedBodyTemplate = new BipedBodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([33]) };
        var robe = later.Armors.AddNew("Robe");
        robe.BipedBodyTemplate = new BipedBodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([34]) };
        later.WriteToBinary(tree.Path("game/Data/Later.esp"));
        tree.File("plugins.txt", "*Later.esp\n");
        var installed = Open(modlist);
        var armor = installed.Records.Kind("Armor");
        var given = installed.Contexts(armor, installed.Records.Catalog(armor).Records)
            .ToDictionary(c => c.FormKey, c => installed.Baseline(c).Select(e => e.Edit.Change).OfType<AddKeyword>().Count(k => k.Keyword == new KeywordForm(vendor)));

        (given[vest.FormKey], given[coat.FormKey], given[robe.FormKey]).ShouldBe((1, 1, 0));
    }

    private static ProjectSession Open(Modlist modlist)
    {
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), BuiltPatchers.All);
        var armor = session.Records.Kind("Armor");
        session.Contexts(armor, session.Records.Catalog(armor).Records);
        return session;
    }

    private const string Conversion = "packs:ECO_AmmoConversion_mod_ECO_W_AC_455Caliber";

    private sealed record EcoGame(ProjectSession Session, FormKey Rounds, FormKey NpcRounds, FormKey HollowPoints, FormKey NpcHollowPoints);

    // ECO's empty .455 conversion, whose recipe waits on its global, and two .455 ammunitions each with a weapon giving NPCs a list of it
    private static EcoGame Eco(TempTree tree)
    {
        tree.Dir("game/Data");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        var eco = new Fallout4Mod(ModKey.FromFileName("Dank_ECO.esp"), Fallout4Release.Fallout4);
        var framework = new GlobalFloat(eco) { EditorID = "ECO_AmmoFramework_455Caliber", Data = 0 };
        eco.Globals.Add(framework);
        var conversion = new WeaponModification(eco) { EditorID = "mod_ECO_W_AC_455Caliber", Name = "AC: .455 Conversion" };
        foreach (var property in new[] { Weapon.Property.NPCAmmoList, Weapon.Property.Ammo })
        {
            conversion.Properties.Add(new ObjectModFormLinkIntProperty<Weapon.Property>
            {
                Property = property,
                Record = new FormLink<IFallout4MajorRecordGetter>(FormKey.Null),
                FunctionType = Mutagen.Bethesda.Fallout4.ObjectModProperty.FormLinkFunctionType.Set,
            });
        }
        eco.ObjectModifications.Add(conversion);
        var recipe = eco.ConstructibleObjects.AddNew("co_mod_ECO_W_AC_455Caliber");
        recipe.CreatedObject.SetTo(conversion.FormKey);
        recipe.Conditions.Add(new ConditionFloat
        {
            CompareOperator = CompareOperator.EqualTo,
            ComparisonValue = 1,
            Data = new FunctionConditionData { Function = Condition.Function.GetGlobalValue, ParameterOneRecord = new FormLink<IFallout4MajorRecordGetter>(framework.FormKey) },
        });
        eco.WriteToBinary(tree.Path("game/Data/Dank_ECO.esp"));
        var calibers = new Fallout4Mod(ModKey.FromFileName("Calibers.esp"), Fallout4Release.Fallout4);
        var rounds = calibers.Ammunitions.AddNew("Ammo455");
        var npcRounds = calibers.LeveledItems.AddNew("LL_Ammo455");
        var webley = calibers.Weapons.AddNew("Webley");
        webley.Ammo.SetTo(rounds);
        webley.NpcAddAmmoList.SetTo(npcRounds);
        var hollowPoints = calibers.Ammunitions.AddNew("Ammo455_HP");
        var npcHollowPoints = calibers.LeveledItems.AddNew("LL_Ammo455_HP");
        var bulldog = calibers.Weapons.AddNew("Bulldog");
        bulldog.Ammo.SetTo(hollowPoints);
        bulldog.NpcAddAmmoList.SetTo(npcHollowPoints);
        calibers.WriteToBinary(tree.Path("game/Data/Calibers.esp"));
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Dank_ECO.esp\n*Calibers.esp\n")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), BuiltPatchers.All);
        var ammunition = session.Records.Kind("Ammunition");
        session.Contexts(ammunition, session.Records.Catalog(ammunition).Records);
        return new EcoGame(session, rounds.FormKey, npcRounds.FormKey, hollowPoints.FormKey, npcHollowPoints.FormKey);
    }

    private static IEnumerable<(Weapon.Property, FormKey)> FormProperties(IFallout4ModDisposableGetter written) =>
        written.ObjectModifications.ShouldHaveSingleItem().ShouldBeAssignableTo<IWeaponModificationGetter>()
            .Properties.OfType<IObjectModFormLinkIntPropertyGetter<Weapon.Property>>().Select(p => (p.Property, p.Record.FormKey));
}
