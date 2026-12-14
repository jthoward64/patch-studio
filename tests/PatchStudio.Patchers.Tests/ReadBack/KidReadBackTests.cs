// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Tests.ReadBack;

public sealed class KidReadBackTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Mod.esp"), SkyrimRelease.SkyrimSE);
    private readonly Keyword _heavy;
    private readonly Keyword _light;
    private readonly Keyword _cloth;
    private readonly Keyword _marked;

    public KidReadBackTests() =>
        (_heavy, _light, _cloth, _marked) = (_master.Keywords.AddNew("ArmorHeavy"), _master.Keywords.AddNew("ArmorLight"), _master.Keywords.AddNew("ArmorClothing"), _mod.Keywords.AddNew("Marked"));

    private TestModlist Modlist() => new(GameRelease.SkyrimSE, _master, _mod);

    [Fact]
    public void EditsOnEveryKindOfRecordKidTagsReadBackAsTheSameKeywords()
    {
        var armor = _mod.Armors.AddNew("Plate");
        armor.Keywords = [_heavy.ToLink()];
        var weapon = _master.Weapons.AddNew("Sword");
        var ammo = _master.Ammunitions.AddNew("Arrow");
        var book = _mod.Books.AddNew("Tome");
        var potion = _mod.Ingestibles.AddNew("Potion");
        var spell = _master.Spells.AddNew("Flames");
        (IMajorRecordGetter, Change)[] edits =
        [
            (armor, new AddKeyword(new KeywordForm(_marked.FormKey))),
            (armor, new AddKeyword(new RuntimeKeyword("Created"))),
            (weapon, new AddKeyword(new KeywordForm(_marked.FormKey))),
            (ammo, new AddKeyword(new KeywordForm(_light.FormKey))),
            (book, new AddKeyword(new KeywordForm(_cloth.FormKey))),
            (potion, new AddKeyword(new KeywordForm(_marked.FormKey))),
            (spell, new AddKeyword(new KeywordForm(_marked.FormKey))),
        ];
        var readBack = new WriterReadBack("kid", Modlist);

        readBack.Write(edits);

        readBack.ShouldExpandAsWritten(edits);
    }

    [Fact]
    public void RulesOverKeywordsPluginsSlotsAndRangesReadBackWithTheFiltersTheWriterSays()
    {
        var mark = new AddKeyword(new KeywordForm(_marked.FormKey));
        WrittenRule[] rules =
        [
            new(new AllOf([new RecordTypeIs("Armor"), new HasKeyword(new KeywordForm(_heavy.FormKey))]), "Armor", [mark]),
            new(new AllOf([new RecordTypeIs("Armor"), new AnyOf([new HasKeyword(new KeywordForm(_heavy.FormKey)), new HasKeyword(new KeywordForm(_light.FormKey))]),
                new Negated(new HasKeyword(new KeywordForm(_cloth.FormKey)))]), "Armor", [mark, new AddKeyword(new KeywordForm(_cloth.FormKey))]),
            new(new AllOf([new RecordTypeIs("Armor"), new AnyOf([new DefinedIn("Mod.esp", TextCase.AsciiInsensitive)]), new AnyOf([new HasBipedSlot(32)])]), "Armor", [mark]),
            new(new AllOf([new RecordTypeIs("Armor"), new InRange(RecordField.ArmorRating, 10, null), new InRange(RecordField.Weight, null, 20)]), "Armor", [mark]),
            new(new AllOf([new RecordTypeIs("Weapon"), new InRange(RecordField.Damage, 5, 15)]), "Weapon", [mark]),
            new(new AllOf([new RecordTypeIs("Book")]), "Book", [mark]),
        ];
        var readBack = new WriterReadBack("kid", Modlist);

        var writer = readBack.Write([], rules);

        readBack.ShouldReadFiltersAsWritten(writer, rules);
        readBack.ShouldApplyRulesAsRead(writer, rules,
        [
            Armor(_master, "Heavy", 40, 30, _heavy),
            Armor(_master, "Light", 15, 8, _light),
            Armor(_master, "LightRobe", 5, 2, _light, _cloth),
            Armor(_mod, "ModCuirass", 0, 25),
            Weapon("Dagger", 4),
            Weapon("Sword", 9),
            _mod.Books.AddNew("Tome"),
        ]);
    }

    private static Armor Armor(SkyrimMod mod, string editorId, float rating, float weight, params Keyword[] keywords)
    {
        var armor = mod.Armors.AddNew(editorId);
        armor.ArmorRating = rating;
        armor.Weight = weight;
        armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
        armor.Keywords = [.. keywords.Select(k => k.ToLink())];
        return armor;
    }

    private Weapon Weapon(string editorId, ushort damage)
    {
        var weapon = _master.Weapons.AddNew(editorId);
        weapon.BasicStats = new WeaponBasicStats { Damage = damage };
        return weapon;
    }
}
