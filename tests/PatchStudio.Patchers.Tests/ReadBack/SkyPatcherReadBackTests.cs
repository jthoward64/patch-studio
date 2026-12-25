// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using Shouldly;

namespace PatchStudio.Patchers.Tests.ReadBack;

public sealed class SkyPatcherReadBackTests
{
    private static readonly string Settings = "[Patcher]\n" + string.Join('\n',
        new[]
        {
            "Ammo", "Armor", "Book", "Cell", "ConstructibleObject", "Container", "Enchantment", "EncounterZone", "FormList", "Ingestible", "Ingredient", "LeveledList",
            "Light", "Location", "MagicEffect", "Misc", "NPC", "Outfit", "Projectile", "RaceHook", "Race", "Reference", "Scroll", "SoulGem", "Spell", "Weapon",
        }.Select(s => $"iEnable{s}Patching=1")) + "\n[Features]\niUpdateRefs=1\n";

    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Mod.esp"), SkyrimRelease.SkyrimSE);
    private readonly Keyword _heavy;
    private readonly Keyword _light;
    private readonly Keyword _marked;
    private readonly Keyword _cloth;

    public SkyPatcherReadBackTests() =>
        (_heavy, _light, _marked, _cloth) =
            (_master.Keywords.AddNew("ArmorHeavy"), _master.Keywords.AddNew("ArmorLight"), _mod.Keywords.AddNew("Marked"), _master.Keywords.AddNew("ArmorClothing"));

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, _mod);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = Settings;
        return modlist;
    }

    [Fact]
    public void KeywordsNamesFieldsSlotsLinksEntriesItemsAndFormListsReadBackAsTheSameChanges()
    {
        var helmet = _master.Armors.AddNew("Helmet");
        helmet.Name = "Helmet";
        helmet.Keywords = [_heavy.ToLink()];
        helmet.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Hair };
        var sword = _mod.Weapons.AddNew("Sword");
        sword.Name = "Sword";
        var arrow = _master.Ammunitions.AddNew("Arrow");
        var tome = _master.Books.AddNew("Tome");
        var potion = _mod.Ingestibles.AddNew("Potion");
        var outfit = _master.Outfits.AddNew("GuardOutfit");
        var sleep = _master.Outfits.AddNew("Sleepwear");
        var faction = _master.Factions.AddNew("GuardFaction");
        var spell = _master.Spells.AddNew("Flames");
        var perk = _master.Perks.AddNew("Armsman");
        var npc = _master.Npcs.AddNew("Guard");
        npc.Name = "Guard";
        npc.Keywords = [_heavy.ToLink()];
        var leveled = _master.LeveledItems.AddNew("LootList");
        var chest = _master.Containers.AddNew("Chest");
        var list = _mod.FormLists.AddNew("List");
        list.Items.Add(tome);
        (IMajorRecordGetter, Change)[] edits =
        [
            (helmet, new AddKeyword(new KeywordForm(_light.FormKey))),
            (helmet, new RemoveKeyword(new KeywordForm(_heavy.FormKey))),
            (helmet, new AddNameTag(NameTagPosition.Prefix, "[L]")),
            (helmet, new SetField(RecordField.ArmorRating, 12)),
            (helmet, new AddBipedSlot(32)),
            (sword, new SetField(RecordField.Damage, 9)),
            (sword, new SetField(RecordField.Speed, 1.25)),
            (sword, new SetName("Épée Меч")),
            (arrow, new SetField(RecordField.Weight, 0.5)),
            (arrow, new AddKeyword(new KeywordForm(_marked.FormKey))),
            (tome, new AddKeyword(new KeywordForm(_marked.FormKey))),
            (potion, new AddKeyword(new KeywordForm(_marked.FormKey))),
            (potion, new SetField(RecordField.Value, 40)),
            (npc, new AddKeyword(new KeywordForm(_marked.FormKey))),
            (npc, new RemoveKeyword(new KeywordForm(_heavy.FormKey))),
            (npc, new SetField(RecordField.Height, 1.1)),
            (npc, new SetLink(RecordLink.DefaultOutfit, outfit.FormKey)),
            (npc, new SetLink(RecordLink.SleepOutfit, sleep.FormKey)),
            (npc, new AddEntry(RecordList.Factions, faction.FormKey, 2)),
            (npc, new AddEntry(RecordList.Spells, spell.FormKey)),
            (npc, new AddEntry(RecordList.Perks, perk.FormKey, 1)),
            (npc, new DistributeItem(arrow.FormKey, Count: 20)),
            (leveled, new DistributeItem(helmet.FormKey, 3, 1)),
            (chest, new DistributeItem(arrow.FormKey, Count: 5)),
            (outfit, new DistributeItem(helmet.FormKey)),
            (list, new AddToFormList(sword.FormKey)),
            (list, new RemoveFromFormList(tome.FormKey)),
        ];
        var readBack = new WriterReadBack("skypatcher", Modlist);

        readBack.Write(edits);

        readBack.ShouldExpandAsWritten(edits);
    }

    [Fact]
    public void RulesOverKeywordsSlotsAndPluginsReadBackWithTheFiltersTheWriterSays()
    {
        WrittenRule[] rules =
        [
            new(new AllOf([new RecordTypeIs("Armor"), new HasKeyword(new KeywordForm(_heavy.FormKey))]), "Armor", [new AddKeyword(new KeywordForm(_marked.FormKey))]),
            new(new AllOf([new RecordTypeIs("Armor"), new AnyOf([new HasKeyword(new KeywordForm(_heavy.FormKey)), new HasKeyword(new KeywordForm(_light.FormKey))]),
                new Negated(new HasKeyword(new KeywordForm(_cloth.FormKey))), new AnyOf([new HasBipedSlot(32)])]), "Armor",
                [new RemoveKeyword(new KeywordForm(_light.FormKey)), new SetField(RecordField.ArmorRating, 40)]),
            new(new AllOf([new RecordTypeIs("Weapon"), new AnyOf([new DefinedIn("Mod.esp", TextCase.AsciiInsensitive)])]), "Weapon",
                [new AddKeyword(new KeywordForm(_marked.FormKey)), new SetField(RecordField.Damage, 7)]),
        ];
        var readBack = new WriterReadBack("skypatcher", Modlist);

        var writer = readBack.Write([], rules);

        readBack.ShouldReadFiltersAsWritten(writer, rules);
        readBack.ShouldApplyRulesAsRead(writer, rules,
        [
            Armor(_master, "Plate", BipedObjectFlag.Body, _heavy),
            Armor(_master, "Leather", BipedObjectFlag.Body, _light),
            Armor(_master, "Boots", BipedObjectFlag.Feet, _light),
            Armor(_mod, "Robe", BipedObjectFlag.Body, _light, _cloth),
            _mod.Weapons.AddNew("ModSword"),
            _master.Weapons.AddNew("IronSword"),
        ]);
    }

    [Fact]
    public void APerkAtARankSkyPatcherDoesNotGiveIsNotWritten()
    {
        var perk = _master.Perks.AddNew("Armsman");
        var npc = _master.Npcs.AddNew("Guard");
        var modlist = Modlist();
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();

        new short[] { 0, 1, 2 }.Select(rank => writer.CanExpress(new Edit(npc.FormKey, new AddEntry(RecordList.Perks, perk.FormKey, rank)), modlist.Context(npc)))
            .ShouldBe([true, true, false]);
    }

    private static Armor Armor(SkyrimMod mod, string editorId, BipedObjectFlag slots, params Keyword[] keywords)
    {
        var armor = mod.Armors.AddNew(editorId);
        armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = slots };
        armor.Keywords = [.. keywords.Select(k => k.ToLink())];
        return armor;
    }
}
