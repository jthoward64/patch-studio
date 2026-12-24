// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Tests.ReadBack;

public sealed class RobCoReadBackTests
{
    private static readonly string Settings = "[Patcher]\n" + string.Join('\n',
        new[] { "Ammo", "Armor", "ConstructibleObject", "Formlist", "Ingestible", "LeveledList", "Misc", "NPC", "ObjectModification", "Race", "Weapon" }
            .Select(s => $"iEnable{s}Patching=1")) + "\n";

    private readonly Fallout4Mod _master = new(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Mod.esp"), Fallout4Release.Fallout4);
    private readonly Keyword _heavy;
    private readonly Keyword _light;
    private readonly Keyword _marked;
    private readonly Keyword _cloth;

    public RobCoReadBackTests() =>
        (_heavy, _light, _marked, _cloth) =
            (_master.Keywords.AddNew("ArmorHeavy"), _master.Keywords.AddNew("ArmorLight"), _mod.Keywords.AddNew("Marked"), _master.Keywords.AddNew("ArmorClothing"));

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.Fallout4, _master, _mod);
        modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = Settings;
        return modlist;
    }

    [Fact]
    public void KeywordsNamesFieldsSlotsLinksItemsAndFormListsReadBackAsTheSameChanges()
    {
        var legendary = _master.Keywords.AddNew("ap_Legendary");
        var naming = _master.InstanceNamingRules.AddNew("dn_Armor");
        var vest = _master.Armors.AddNew("Vest");
        vest.Name = "Vest";
        vest.Keywords = [_heavy.ToLink()];
        vest.BipedBodyTemplate = new BipedBodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([33]) };
        var ammo = _master.Ammunitions.AddNew("Ammo10mm");
        var gun = _mod.Weapons.AddNew("Pistol");
        gun.Name = "Pistol";
        var raider = _master.Npcs.AddNew("Raider");
        var race = _master.Races.AddNew("HumanRace");
        var bench = _master.Keywords.AddNew("WorkbenchArmor");
        var recipe = _master.ConstructibleObjects.AddNew("RecipeVest");
        var list = _master.LeveledItems.AddNew("LootList");
        var chest = _master.Containers.AddNew("Chest");
        var forms = _mod.FormLists.AddNew("Forms");
        forms.Items.Add(vest);
        (IMajorRecordGetter, Change)[] edits =
        [
            (vest, new AddKeyword(new KeywordForm(_light.FormKey))),
            (vest, new RemoveKeyword(new KeywordForm(_heavy.FormKey))),
            (vest, new SetField(RecordField.Weight, 2.5)),
            (vest, new SetField(RecordField.ArmorRating, 30)),
            (vest, new AddNameTag(NameTagPosition.Suffix, "[X]")),
            (vest, new AddBipedSlot(41)),
            (vest, new RemoveBipedSlot(33)),
            (vest, new AddAttachParentSlot(legendary.FormKey)),
            (vest, new SetLink(RecordLink.InstanceNamingRule, naming.FormKey)),
            (gun, new SetField(RecordField.Damage, 18)),
            (gun, new SetField(RecordField.RangeMax, 512)),
            (gun, new SetLink(RecordLink.Ammo, ammo.FormKey)),
            (gun, new SetName("Pistolet à Пар")),
            (ammo, new AddKeyword(new KeywordForm(_marked.FormKey))),
            (raider, new AddKeyword(new KeywordForm(_marked.FormKey))),
            (raider, new DistributeItem(gun.FormKey)),
            (race, new AddKeyword(new KeywordForm(_marked.FormKey))),
            (recipe, new SetLink(RecordLink.WorkbenchKeyword, bench.FormKey)),
            (list, new DistributeItem(gun.FormKey, 5, 2)),
            (chest, new DistributeItem(ammo.FormKey, Count: 50)),
            (forms, new AddToFormList(gun.FormKey)),
            (forms, new RemoveFromFormList(vest.FormKey)),
        ];
        var readBack = new WriterReadBack("robco", Modlist);

        readBack.Write(edits);

        readBack.ShouldExpandAsWritten(edits);
    }

    [Fact]
    public void RulesOverKeywordsSlotsAndPluginsReadBackWithTheFiltersTheWriterSays()
    {
        WrittenRule[] rules =
        [
            new(new AllOf([new RecordTypeIs("Armor"), new HasKeyword(new KeywordForm(_heavy.FormKey)), new Negated(new HasKeyword(new KeywordForm(_cloth.FormKey)))]), "Armor",
                [new AddKeyword(new KeywordForm(_marked.FormKey)), new SetField(RecordField.ArmorRating, 40)]),
            new(new AllOf([new RecordTypeIs("Armor"), new AnyOf([new HasBipedSlot(33), new HasBipedSlot(41)])]), "Armor", [new SetField(RecordField.Weight, 1)]),
            new(new AllOf([new RecordTypeIs("Weapon"), new AnyOf([new DefinedIn("Mod.esp", TextCase.AsciiInsensitive)])]), "Weapon",
                [new RemoveKeyword(new KeywordForm(_light.FormKey)), new SetField(RecordField.Damage, 7)]),
        ];
        var readBack = new WriterReadBack("robco", Modlist);

        var writer = readBack.Write([], rules);

        readBack.ShouldReadFiltersAsWritten(writer, rules);
        readBack.ShouldApplyRulesAsRead(writer, rules,
        [
            Armor(_master, "Plate", 33, _heavy),
            Armor(_master, "Robe", 33, _heavy, _cloth),
            Armor(_master, "Hat", 46, _light),
            Weapon(_mod, "ModPistol", _light),
            Weapon(_master, "Pipe"),
        ]);
    }

    private static Armor Armor(Fallout4Mod mod, string editorId, int slot, params Keyword[] keywords)
    {
        var armor = mod.Armors.AddNew(editorId);
        armor.BipedBodyTemplate = new BipedBodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([slot]) };
        armor.Keywords = [.. keywords.Select(k => k.ToLink())];
        return armor;
    }

    private static Weapon Weapon(Fallout4Mod mod, string editorId, params Keyword[] keywords)
    {
        var weapon = mod.Weapons.AddNew(editorId);
        weapon.Keywords = [.. keywords.Select(k => k.ToLink())];
        return weapon;
    }
}
