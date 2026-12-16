// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Fis;

public sealed class FisComplexSorterFieldTests
{
    private const string PackFile = "Complex Sorter/Plugins/Pack.ini";
    private const string Header = "[Plugin]\nid = pack\nactiveDefault = true\nuseTagSet = FIS\n";
    private const string TagSet = "[TagSet.FIS]\nhit=[Hit]\nclothes=[Clothes]\n";

    private readonly Fallout4Mod _game = new(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);
    private readonly Dictionary<string, (string Section, IMajorRecordGetter Record)> _items;

    public FisComplexSorterFieldTests() => _items = Items();

    [Theory]
    [InlineData("WEAP", "\"DNAM - Data\\Animation Type\" equals Grenade|Mine", true)]
    [InlineData("WEAP", "\"DNAM - Data\\Flags\" hasFlag \"Not Used In Normal Combat|Non Hostile|Can't Drop|Embedded Weapon|Not Playable\"", true)]
    [InlineData("WEAP", "\"DNAM - Data\\Flags\" hasFlag \"Non Hostile\"", false)]
    [InlineData("WEAP", "\"DNAM - Data\\Flags\" hasOnlyFlags \"Not Used In Normal Combat|Automatic\"", true)]
    [InlineData("WEAP", "\"ETYP - Equipment Type:link:EDID\" equals BothHands|BothHandsLeftOptional|RightHand", true)]
    [InlineData("WEAP", "\"OBTE\\OBTE - Count\" numEquals 0", true)]
    [InlineData("WEAP", "not KWDA exists", false)]
    [InlineData("WEAP", "APPR hasKeyword ap_any_ECO_EE", true)]
    [InlineData("WEAP", "\"Record Header\\Record Flags\\Non-Playable\" equals 1", true)]
    [InlineData("WEAP", "Model\\MODL contains \"Grenade.nif\"", true)]
    [InlineData("WEAP", "\"KWDA\\[0]\" endsWith \"[KYWD:00102150]\"", true)]
    [InlineData("WEAP", "\"KWDA\\[1]\" endsWith \"[KYWD:00102150]\"", false)]
    [InlineData("WEAP", "\"KWDA:keywordsCount\" numEquals 2", true)]
    [InlineData("WEAP", "INRD:link:\"Record Header\\Signature\" equals INNR", true)]
    [InlineData("WEAP", "\"Record Header\\FormID\" beginsWith \"Gear_Gun \", \"Record Header\\FormID\" contains \"Pipe Grenade\", \"Record Header\\FormID\" contains \"[WEAP:??\"", true)]
    [InlineData("ALCH", "EFFECTS contains RestoreHealthFood", true)]
    [InlineData("ALCH", "\"ENIT\\Sound - Consume\" contains HumanDrink|DLC03NPCHumanChemsSludgePack", true)]
    [InlineData("ALCH", "\"ENIT\\Addiction Chance\" greaterThan 0", true)]
    [InlineData("ALCH", "\"Record Header\\Record Flags\" hasFlag Medicine", true)]
    [InlineData("ALCH", "KEYWORDS contains ObjectTypeAlcohol, PTRN contains \"Food_BeerBottle\"", true)]
    [InlineData("ALCH", "\"DATA - Weight\" numEquals 0.5", true)]
    [InlineData("AMMO", "\"DNAM - DNAM\\Flags\" hasFlag \"Has Count Based 3D\", not \"DNAM - DNAM\\Projectile\" contains BroadsiderProjectile", true)]
    [InlineData("AMMO", "\"DNAM - DNAM\\Projectile\" contains Laser|Rocket|Incendiary", false)]
    [InlineData("MISC", "CVPA exists, PTRN beginsWith Component", true)]
    [InlineData("MISC", "\"CVPA - Components\\[0]\\Count\" numEquals 2", true)]
    [InlineData("MISC", "not \"CVPA - Components\" exists", false)]
    [InlineData("MISC", "FIMD exists", false)]
    [InlineData("MISC", "\"DATA - Data\\Weight\" numEquals 0.1", true)]
    [InlineData("MISC", "\"DATA - Data\\Weight\" greaterThan 0.1", false)]
    [InlineData("MISC", "\"DATA - Data\\Weight\" equals 0.100000", true)]
    [InlineData("NOTE", "DNAM equals Voice|Sound", true)]
    [InlineData("NOTE", "\"DNAM - Type\" equals Terminal", false)]
    [InlineData("BOOK", "INAM contains \"HighPoly_SurgicalJournal01 [STAT:001D1CB4]\"", true)]
    [InlineData("LVLI", "\"SPECIAL:LeveledItemReference:DATA - DATA\\Weight\" numEquals 0.25", false)]
    [InlineData("KEYS", "\"SPECIAL:LeveledItemReference:DATA - DATA\\Weight\" numEquals 0.25", true)]
    [InlineData("KEYS", "FULL exists", false)]
    [InlineData("OMOD", "\"Record Header\\FormID\" contains Laser|PlasmaGun, \"DATA\\Attach Point\" contains ap_gun_receiver, EDID contains Receiver", true)]
    [InlineData("OMOD", "\"KEYWORDS:DATA - Data\\Attach Parent Slots\" contains ap_LEO_ScrapOption", true)]
    [InlineData("OMOD", "\"DATA - Data\\Attach Point:link:EDID\" equals ap_Legendary", false)]
    [InlineData("OMOD", "LNAM contains Gear_LooseLaser", true)]
    [InlineData("ARMO", "SPECIAL:recordHasHumanRace", true)]
    [InlineData("ARMO", "RNAM contains SuperMutantRace", true)]
    [InlineData("ARMO", "DAMA\\Resistance\\[0] contains dtRadiationExposure", true)]
    [InlineData("ARMO", "SPECIAL:IsArmor", true)]
    [InlineData("ARMO", "\"Models\\Model\\MODL:link:Additional Races\\[1]\" contains HumanRace", true)]
    [InlineData("ARMO", "\"OBTE\\OBTE - Count\" numEquals 0", false)]
    [InlineData("LVLI", "\"SPECIAL:LeveledItemReference:DNAM - Data\\Animation Type\" equals Bow|Gun|Grenade", true)]
    [InlineData("LVLI", "\"SPECIAL:LeveledItemReference:Record Header\\Signature\" equals ARMO", false)]
    [InlineData("LVLI", "not ONAM exists", false)]
    public void ShippedConditionsReadTheRecordsFieldsAsXEditNamesThem(string item, string condition, bool holds)
    {
        var modlist = Modlist();
        var (section, record) = _items[item];
        modlist.Files[PackFile] = Header + $"[Rules.{section}]\n{condition} = hit\n* = clothes\n" + TagSet;

        Tag(modlist, record).ShouldBe(holds ? "Hit" : "Clothes");
    }

    [Fact]
    public void ARuleForEveryTypeReadsTheFieldsOfTheRecordItSorts()
    {
        var modlist = Modlist();
        modlist.Files[PackFile] = Header + "[Rules.WEAP]\n* = clothes\n[Rules.ARMO]\n* = clothes\n" + TagSet;
        modlist.Files["Complex Sorter/Rules (Mods)/Gear.ini"] = "[ALL]\n\"DNAM - Data\\Animation Type\" equals Grenade = hit\nRNAM contains SuperMutantRace = hit\n";

        (Tag(modlist, _items["WEAP"].Record), Tag(modlist, _items["ARMO"].Record)).ShouldBe(("Hit", "Hit"));
    }

    [Fact]
    public void RulesOnRecipesAddonsAndListsThePluginsShipAreReadNotLeftOut()
    {
        var modlist = Modlist();
        modlist.Files[PackFile] = Header
            + "[Rules.COBJ.prefilter.beforeMain]\n"
            + "CNAM:link:\"Record Header\\Signature\" equals ALCH, \"FNAM\\[0]\" endsWith \"[KYWD:00102150]\" = IGNORE\n"
            + "CNAM:link:\"Record Header\\Signature\" equals AMMO|ARMO|WEAP = KEEP\n"
            + "BNAM exists = KEEP\n"
            + "[Rules.COBJ.beforeMain]\n"
            + "not CNAM:link:\"DNAM - Data\\Animation Type\" equals Grenade|Mine = hit\n"
            + "not CNAM:link:\"CVPA - Components\\[0]\\Count\" numEquals 0 = hit\n"
            + "\"FNAM - Category:keywordsCount\" numEquals 0 = hit\n"
            + "[Rules.ARMA.prefilter.beforeMain]\n"
            + "\"Additional Races\\[0]:link:EDID\" equals SynthGen2RaceValentine = KEEP\n"
            + "\"RNAM - Race:link:EDID\" equals HumanRace = KEEP\n"
            + "[Rules.ARMA.beforeMain]\n"
            + "\"Additional Races\" exists = hit\n"
            + "[Rules.LVLI.prefilter]\nnot ONAM exists = IGNORE\n"
            + TagSet;
        var log = new FakeLogger();

        BuiltPatchers.Get("fis").Open(modlist, log).Session.ShouldNotBeNull().Recipes.Single().Settings.ShouldNotBeEmpty();

        log.Lines.ShouldBeEmpty();
    }

    [Fact]
    public void ConditionsReadAnItemsEffectsAndKeywordsAsEarlierLayersLeaveThem()
    {
        var beer = _items["ALCH"].Record;
        var rads = _mod.MagicEffects.AddNew("RestoreRadsChem").FormKey;
        var health = _mod.MagicEffects.Single(e => e.EditorID == "RestoreHealthFood").FormKey;
        var modlist = Modlist();
        modlist.Files[PackFile] = Header + "[Rules.ALCH]\nEFFECTS contains RestoreHealthFood = clothes\nEFFECTS contains RestoreRadsChem = hit\nKEYWORDS contains Gear_Runtime = hit\n" + TagSet;

        Tag(modlist, beer, new AddEffect(rads, 1, 0, 0)).ShouldBe("Clothes");
        Tag(modlist, beer, new RemoveEffect(health), new AddEffect(rads, 1, 0, 0)).ShouldBe("Hit");
        Tag(modlist, beer, new RemoveEffect(health)).ShouldBeNull();
        Tag(modlist, beer, new RemoveEffect(health), new AddKeyword(new RuntimeKeyword("Gear_Runtime"))).ShouldBe("Hit");
    }

    [Fact]
    public void ConditionsReadAnArmorsAddonsAsEarlierLayersLeaveThem()
    {
        var (_, suit) = _items["ARMO"];
        ((Armor)suit).Armatures[0].AddonIndex = 3;
        var addon = ((Armor)suit).Armatures[0].ArmorAddon.FormKey;
        var mutant = _mod.ArmorAddons.AddNew("Gear_MutantAA");
        mutant.Race.SetTo(_mod.Races.Single(r => r.EditorID == "SuperMutantRace"));
        var modlist = Modlist();
        modlist.Files[PackFile] = Header + "[Rules.ARMO]\nSPECIAL:recordHasHumanRace = clothes\n\"Models\\[0]\\MODL\" contains Gear_MutantAA, \"Models\\[0]\\INDX\" numEquals 3 = hit\n" + TagSet;

        Tag(modlist, suit).ShouldBe("Clothes");
        Tag(modlist, suit, new ReplaceLinks(addon, mutant.FormKey)).ShouldBe("Hit");
    }

    private static string? Tag(TestModlist modlist, IMajorRecordGetter item) =>
        BuiltPatchers.Open("fis", modlist).Recipes.Single().Suggest(modlist.Context(item), RecipeAsk.Shown(modlist)).SingleOrDefault()?.Trait["fis:".Length..];

    // the item as Edits of an earlier layer leave it
    private static string? Tag(TestModlist modlist, IMajorRecordGetter item, params Change[] changes) =>
        BuiltPatchers.Open("fis", modlist).Recipes.Single()
            .Suggest(EffectiveContext.Of(modlist.Context(item), changes.Select(c => new Edit(item.FormKey, c)), modlist), RecipeAsk.Shown(modlist)).SingleOrDefault()?.Trait["fis:".Length..];

    // a record of each type the theory reads, by name with the section sorting it, with the game master's forms at their own IDs so their runtime form IDs show in link text
    private Dictionary<string, (string Section, IMajorRecordGetter Record)> Items()
    {
        var chemlab = new Keyword(new FormKey(_game.ModKey, 0x102150), Fallout4Release.Fallout4) { EditorID = "WorkbenchChemlab" };
        _game.Keywords.Add(chemlab);
        var journal = new Static(new FormKey(_game.ModKey, 0x1D1CB4), Fallout4Release.Fallout4) { EditorID = "HighPoly_SurgicalJournal01" };
        _game.Statics.Add(journal);
        var human = new Race(new FormKey(_game.ModKey, 0x13746), Fallout4Release.Fallout4) { EditorID = "HumanRace" };
        _game.Races.Add(human);

        var naming = _mod.InstanceNamingRules.AddNew("dn_Test");
        var gun = _mod.Weapons.AddNew("Gear_Gun");
        gun.Name = "Pipe Grenade";
        gun.AnimationType = Weapon.AnimationTypes.Grenade;
        gun.Flags = Weapon.Flag.NotUsedInNormalCombat;
        gun.MajorFlags = Weapon.MajorFlag.NonPlayable;
        gun.EquipmentType.SetTo(_mod.EquipTypes.AddNew("BothHands"));
        gun.Keywords = [chemlab.ToLink(), _mod.Keywords.AddNew("WeaponTypeExplosive").ToLink()];
        gun.AttachParentSlots = [_mod.Keywords.AddNew("ap_any_ECO_EE").ToLink()];
        gun.InstanceNaming.SetTo(naming);
        gun.Model = new Model { File = "Weapons\\Grenade\\Grenade.nif" };

        var beer = _mod.Ingestibles.AddNew("Gear_Beer");
        beer.Name = "Beer";
        beer.Keywords = [_mod.Keywords.AddNew("ObjectTypeAlcohol").ToLink()];
        beer.Effects.Add(new Effect { BaseEffect = _mod.MagicEffects.AddNew("RestoreHealthFood").ToNullableLink() });
        beer.ConsumeSound.SetTo(_mod.SoundDescriptors.AddNew("NPCHumanDrinkGeneric"));
        beer.AddictionChance = 0.1f;
        beer.Weight = 0.5f;
        beer.MajorFlags = Ingestible.MajorFlag.Medicine;
        beer.PreviewTransform.SetTo(_mod.Transforms.AddNew("Food_BeerBottle"));

        var ammo = _mod.Ammunitions.AddNew("Gear_Ammo");
        ammo.Name = "Shells";
        ammo.Flags = Ammunition.Flag.HasCountBased3d;
        ammo.Projectile.SetTo(_mod.Projectiles.AddNew("ShotgunProjectile"));

        var scrap = _mod.MiscItems.AddNew("Gear_Scrap");
        scrap.Name = "Scrap";
        scrap.Weight = 0.1f;
        scrap.Components = [new MiscItemComponent { Component = _mod.Components.AddNew("c_Steel").ToLink(), Count = 2 }];
        scrap.PreviewTransform.SetTo(_mod.Transforms.AddNew("ComponentPreview"));

        var tape = _mod.Holotapes.AddNew("Gear_Tape");
        tape.Name = "Tape";
        tape.Data = new HolotapeVoice();

        var book = _mod.Books.AddNew("Gear_Journal");
        book.Name = "Journal";
        book.InventoryArt.SetTo(journal);

        var key = _mod.Keys.AddNew("Gear_Key");
        key.Name = "Key";
        key.Weight = 0.25f;

        var loose = _mod.MiscItems.AddNew("Gear_LooseLaser");
        var receiver = new WeaponModification(_mod) { EditorID = "Gear_LaserReceiver", Name = "Receiver" };
        receiver.AttachPoint.SetTo(_mod.Keywords.AddNew("ap_gun_receiver"));
        receiver.AttachParentSlots.Add(_mod.Keywords.AddNew("ap_LEO_ScrapOption").ToLink());
        receiver.LooseMod.SetTo(loose);
        _mod.ObjectModifications.Add(receiver);

        var addon = _mod.ArmorAddons.AddNew("Gear_SuitAA");
        addon.Race.SetTo(_mod.Races.AddNew("GhoulRace"));
        addon.AdditionalRaces.Add(_mod.Races.AddNew("SynthGen2RaceValentine").ToLink());
        addon.AdditionalRaces.Add(human.ToLink());
        // the game's own damage types are of Mutagen's indexed kind, which a link typed for the plain kind also names
        var radiation = new DamageTypeIndexed(new FormKey(_game.ModKey, 0x60A85), Fallout4Release.Fallout4) { EditorID = "dtRadiationExposure" };
        _game.DamageTypes.Add(radiation);
        var poison = new DamageTypeIndexed(new FormKey(_game.ModKey, 0x60A84), Fallout4Release.Fallout4) { EditorID = "dtPoisonExposure" };
        _game.DamageTypes.Add(poison);
        var suit = _mod.Armors.AddNew("Gear_Suit");
        suit.Name = "Suit";
        suit.Race.SetTo(_mod.Races.AddNew("SuperMutantRace"));
        suit.Armatures.Add(new ArmorAddonModel { ArmorAddon = addon.ToNullableLink() });
        // xEdit reads resistances in file order, so the radiation one is the first though another sorts before it
        suit.Resistances =
        [
            new ArmorResistance { DamageType = new FormLink<IDamageTypeGetter>(radiation.FormKey), Value = 5 },
            new ArmorResistance { DamageType = new FormLink<IDamageTypeGetter>(poison.FormKey), Value = 1 },
        ];
        suit.ObjectTemplates = [new ObjectTemplate<Armor.Property>()];

        var inner = _mod.LeveledItems.AddNew("Gear_Inner");
        inner.Entries = [Entry(gun)];
        var keys = _mod.LeveledItems.AddNew("Gear_Keys");
        keys.OverrideName = "Keys";
        keys.Entries = [Entry(key)];
        var list = _mod.LeveledItems.AddNew("Gear_List");
        list.OverrideName = "Loot";
        list.Entries = [Entry(inner), Entry(suit)];

        return new(StringComparer.Ordinal)
        {
            ["WEAP"] = ("WEAP", gun),
            ["ALCH"] = ("ALCH", beer),
            ["AMMO"] = ("AMMO", ammo),
            ["MISC"] = ("MISC", scrap),
            ["NOTE"] = ("NOTE", tape),
            ["BOOK"] = ("BOOK", book),
            ["OMOD"] = ("OMOD", receiver),
            ["ARMO"] = ("ARMO", suit),
            ["LVLI"] = ("LVLI", list),
            ["KEYS"] = ("LVLI", keys),
        };
    }

    private static LeveledItemEntry Entry(IMajorRecordGetter item) =>
        new() { Data = new LeveledItemEntryData { Reference = new FormLink<IItemGetter>(item.FormKey), Level = 1, Count = 1 } };

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.Fallout4, _game, _mod);
        modlist.Files["Interface/ItemSorter/FIS (FallUI Item Sorter).xml"] =
            """<TagConfiguration><tags iconLibraryFile="Lib.swf"><tag keyword="Hit" icon="I.Hit" /><tag keyword="Clothes" icon="I.Clothes" /></tags></TagConfiguration>""";
        return modlist;
    }
}
