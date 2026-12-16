// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>Each kind of Edit a project makes, written to a Skyrim plugin and read back.</summary>
public sealed class SkyrimEditExportTests
{
    public static TheoryData<string, RecordField, double> Fields { get; } = new()
    {
        { "Armor", RecordField.Weight, 12.5 }, { "Armor", RecordField.Value, 300 }, { "Armor", RecordField.ArmorRating, 42 },
        { "Weapon", RecordField.Weight, 9.5 }, { "Weapon", RecordField.Value, 250 }, { "Weapon", RecordField.Damage, 17 },
        { "Ammunition", RecordField.Weight, 0.5 }, { "Ammunition", RecordField.Value, 3 }, { "Ammunition", RecordField.Damage, 11 },
        { "Ingestible", RecordField.Weight, 0.25 }, { "Ingestible", RecordField.Value, 40 },
        { "Ingredient", RecordField.Weight, 0.1 }, { "Ingredient", RecordField.Value, 7 },
        { "Book", RecordField.Weight, 1 }, { "Book", RecordField.Value, 60 },
        { "MiscItem", RecordField.Weight, 2 }, { "MiscItem", RecordField.Value, 15 },
        { "SoulGem", RecordField.Weight, 0.5 }, { "SoulGem", RecordField.Value, 100 },
        { "Key", RecordField.Weight, 0 }, { "Key", RecordField.Value, 5 },
    };

    [Theory]
    [MemberData(nameof(Fields))]
    public void ASetFieldIsWrittenOnEveryKindThatHasIt(string kind, RecordField field, double value)
    {
        using var game = new SkyrimMo2();
        var record = Add(game.Mod("Goods"), kind);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        ListedRecord.Of(session, record.FormKey, kind);

        using var written = Export(game, session, [new Edit(record.FormKey, new SetField(field, value))]);

        Read(written.EnumerateMajorRecords().Single(r => r.FormKey == record.FormKey), field).ShouldBe(value, 0.001);
    }

    [Fact]
    public void AnItemIsDistributedIntoLeveledListsContainersOutfitsAndNpcs()
    {
        using var game = new SkyrimMo2();
        var goods = game.Mod("Goods");
        var helmet = goods.Armors.AddNew("Helmet");
        var list = goods.LeveledItems.AddNew("LItemHelmets");
        list.Entries = [];
        var chest = goods.Containers.AddNew("Chest");
        var outfit = goods.Outfits.AddNew("GuardOutfit");
        outfit.Items = [];
        var guard = goods.Npcs.AddNew("Guard");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        foreach (var (key, kind) in new[] { (helmet.FormKey, "Armor"), (list.FormKey, "LeveledItem"), (chest.FormKey, "Container"), (outfit.FormKey, "Outfit"), (guard.FormKey, "Npc") })
        {
            ListedRecord.Of(session, key, kind);
        }

        using var written = Export(game, session,
        [
            new Edit(list.FormKey, new DistributeItem(helmet.FormKey, 5, 2)),
            new Edit(chest.FormKey, new DistributeItem(helmet.FormKey, 1, 3)),
            new Edit(outfit.FormKey, new DistributeItem(helmet.FormKey)),
            new Edit(guard.FormKey, new DistributeItem(helmet.FormKey, 1, 1)),
        ]);

        var entry = written.LeveledItems.Single().Entries!.ShouldHaveSingleItem().Data!;
        (entry.Reference.FormKey, entry.Level, entry.Count).ShouldBe((helmet.FormKey, (short)5, (short)2));
        var item = written.Containers.Single().Items!.ShouldHaveSingleItem().Item;
        (item.Item.FormKey, item.Count).ShouldBe((helmet.FormKey, 3));
        written.Outfits.Single().Items!.Select(i => i.FormKey).ShouldBe([helmet.FormKey]);
        written.Npcs.Single().Items!.ShouldHaveSingleItem().Item.Item.FormKey.ShouldBe(helmet.FormKey);
    }

    [Fact]
    public void NamesTagsAndKeywordsAreWrittenAndARuntimeKeywordIsDefinedInThePlugin()
    {
        using var game = new SkyrimMo2("ArmorLight");
        var cuirass = game.Mod("Goods").Armors.AddNew("Cuirass");
        cuirass.Name = "Old Cuirass";
        cuirass.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorLight"))];
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        ListedRecord.Of(session, cuirass.FormKey);

        using var written = Export(game, session,
        [
            new Edit(cuirass.FormKey, new SetName("Cuirass")),
            new Edit(cuirass.FormKey, new AddNameTag(NameTagPosition.Suffix, "[Light]")),
            new Edit(cuirass.FormKey, new RemoveKeyword(new KeywordForm(game.Keyword("ArmorLight")))),
            new Edit(cuirass.FormKey, new AddKeyword(new RuntimeKeyword("PS_Tested"))),
        ]);

        var armor = written.Armors.Single();
        armor.Name!.String.ShouldBe("Cuirass [Light]");
        var defined = written.Keywords.ShouldHaveSingleItem();
        defined.EditorID.ShouldBe("PS_Tested");
        armor.Keywords!.Select(k => k.FormKey).ShouldBe([defined.FormKey]);
    }

    [Fact]
    public void AnExportedPluginImportsBackAsTheSameEdits()
    {
        using var game = new SkyrimMo2();
        var goods = game.Mod("Goods");
        var tag = goods.Keywords.AddNew("GoodsTag");
        var cuirass = goods.Armors.AddNew("Cuirass");
        var sword = goods.Weapons.AddNew("Sword");
        sword.BasicStats = new WeaponBasicStats { Weight = 10, Value = 50, Damage = 5 };
        var chest = goods.Containers.AddNew("Chest");
        var gear = goods.FormLists.AddNew("Gear");
        gear.Items.AddRange([cuirass.ToLink<ISkyrimMajorRecordGetter>(), sword.ToLink<ISkyrimMajorRecordGetter>(), cuirass.ToLink<ISkyrimMajorRecordGetter>()]);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        foreach (var (key, kind) in new[] { (cuirass.FormKey, "Armor"), (sword.FormKey, "Weapon"), (chest.FormKey, "Container"), (gear.FormKey, "FormList") })
        {
            ListedRecord.Of(session, key, kind);
        }
        Edit[] edits =
        [
            new Edit(cuirass.FormKey, new SetField(RecordField.ArmorRating, 30)),
            new Edit(sword.FormKey, new SetField(RecordField.Damage, 9)),
            new Edit(sword.FormKey, new SetField(RecordField.Value, 120)),
            new Edit(cuirass.FormKey, new AddKeyword(new KeywordForm(tag.FormKey))),
            new Edit(chest.FormKey, new DistributeItem(sword.FormKey, 1, 2)),
            new Edit(gear.FormKey, new RemoveFromFormList(cuirass.FormKey)),
            new Edit(gear.FormKey, new AddToFormList(chest.FormKey)),
        ];
        using (var exported = Export(game, session, edits))
        {
            exported.FormLists.Single().Items.Select(i => i.FormKey).ShouldBe([sword.FormKey, chest.FormKey]);
        }
        File.Copy(game.Tree.Path("out/Out.esp"), game.Tree.Path("game/Data/Out.esp"));
        File.AppendAllText(game.Tree.Path("MO2/profiles/P/plugins.txt"), "*Out.esp\n");

        var imported = EspImporter.Import(SkyrimMo2.Open(modlist, Project.Of([])).Records, ModKey.FromFileName("Out.esp"), Project.Of([]));

        imported.Carried.ShouldBeEmpty();
        imported.Actions.Cast<AddRule>().Select(a => a.Rule).ShouldBe(edits.Select(Rule.For), ignoreOrder: true);
    }

    [Fact]
    public void ARecipesItemsAndConditionsAreWrittenAndImportBackAsTheSameEdits()
    {
        using var game = new SkyrimMo2();
        var goods = game.Mod("Goods");
        var (iron, leather, steel) = (goods.MiscItems.AddNew("Iron"), goods.MiscItems.AddNew("Leather"), goods.MiscItems.AddNew("Steel"));
        var (option, threshold) = (new GlobalShort(goods) { EditorID = "Option", Data = 1 }, new GlobalShort(goods) { EditorID = "Threshold", Data = 2 });
        goods.Globals.Add(option);
        goods.Globals.Add(threshold);
        var recipe = goods.ConstructibleObjects.AddNew("Recipe");
        recipe.Items =
        [
            new ContainerEntry { Item = new ContainerItem { Item = iron.ToLink<IItemGetter>(), Count = 2 } },
            new ContainerEntry { Item = new ContainerItem { Item = leather.ToLink<IItemGetter>(), Count = 1 } },
        ];
        var optionData = new GetGlobalValueConditionData();
        optionData.Global.Link.SetTo(option.FormKey);
        recipe.Conditions.Add(new ConditionFloat { CompareOperator = CompareOperator.EqualTo, ComparisonValue = 1, Data = optionData });
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        ListedRecord.Of(session, recipe.FormKey, "ConstructibleObject");
        var had = new RecordCondition("GetGlobalValue", option.FormKey, "EqualTo", 1);
        var added = new RecordCondition("GetGlobalValue", threshold.FormKey, "GreaterThanOrEqualTo", null, option.FormKey, Or: true);
        var chest = goods.Containers.AddNew("Chest");
        var elsewhere = new RecordCondition("GetItemCount", iron.FormKey, "EqualTo", 0, RunOn: "Reference", Reference: chest.FormKey);
        Edit[] edits =
        [
            new Edit(recipe.FormKey, new SetField(RecordField.CreatedObjectCount, 4)),
            new Edit(recipe.FormKey, new SetIngredient(iron.FormKey, 3)),
            new Edit(recipe.FormKey, new RemoveIngredient(leather.FormKey)),
            new Edit(recipe.FormKey, new SetIngredient(steel.FormKey, 1)),
            new Edit(recipe.FormKey, new RemoveCondition(had)),
            new Edit(recipe.FormKey, new AddCondition(added)),
            new Edit(recipe.FormKey, new AddCondition(elsewhere)),
        ];

        using (var written = Export(game, session, edits))
        {
            var made = written.ConstructibleObjects.Single();
            made.Items!.Select(e => (e.Item.Item.FormKey, e.Item.Count)).ShouldBe([(iron.FormKey, 3), (steel.FormKey, 1)]);
            made.CreatedObjectCount.ShouldBe((ushort)4);
            made.Conditions.Count.ShouldBe(2);
            (made.Conditions[1].Data.RunOnType, made.Conditions[1].Data.Reference.FormKey).ShouldBe((Condition.RunOnType.Reference, chest.FormKey));
            var condition = made.Conditions[0].ShouldBeAssignableTo<IConditionGlobalGetter>()!;
            (condition.ComparisonValue.FormKey, condition.CompareOperator, condition.Flags.HasFlag(Condition.Flag.OR)).ShouldBe((option.FormKey, CompareOperator.GreaterThanOrEqualTo, true));
            condition.Data.ShouldBeAssignableTo<IGetGlobalValueConditionDataGetter>()!.Global.Link.FormKey.ShouldBe(threshold.FormKey);
        }
        File.Copy(game.Tree.Path("out/Out.esp"), game.Tree.Path("game/Data/Out.esp"));
        File.AppendAllText(game.Tree.Path("MO2/profiles/P/plugins.txt"), "*Out.esp\n");

        var imported = EspImporter.Import(SkyrimMo2.Open(modlist, Project.Of([])).Records, ModKey.FromFileName("Out.esp"), Project.Of([]));

        imported.Carried.ShouldBeEmpty();
        imported.Actions.Cast<AddRule>().Select(a => a.Rule).ShouldBe(edits.Select(Rule.For), ignoreOrder: true);
    }

    private static ISkyrimModDisposableGetter Export(SkyrimMo2 game, ProjectSession session, IReadOnlyList<Edit> edits)
    {
        session.Do([.. edits.Select(e => new AddRule(e))]).Problems.ShouldBeEmpty();
        var result = session.ExportAs(ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false);
        result.Problems.ShouldBeEmpty();
        return SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
    }

    private static SkyrimMajorRecord Add(SkyrimMod mod, string kind) => kind switch
    {
        "Armor" => mod.Armors.AddNew("Thing"),
        "Weapon" => mod.Weapons.AddNew("Thing"),
        "Ammunition" => mod.Ammunitions.AddNew("Thing"),
        "Ingestible" => mod.Ingestibles.AddNew("Thing"),
        "Ingredient" => mod.Ingredients.AddNew("Thing"),
        "Book" => mod.Books.AddNew("Thing"),
        "MiscItem" => mod.MiscItems.AddNew("Thing"),
        "SoulGem" => mod.SoulGems.AddNew("Thing"),
        "Key" => mod.Keys.AddNew("Thing"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    private static double Read(IMajorRecordGetter record, RecordField field) => (record, field) switch
    {
        (IArmorGetter a, RecordField.Weight) => a.Weight,
        (IArmorGetter a, RecordField.Value) => a.Value,
        (IArmorGetter a, RecordField.ArmorRating) => a.ArmorRating,
        (IWeaponGetter w, RecordField.Weight) => w.BasicStats!.Weight,
        (IWeaponGetter w, RecordField.Value) => w.BasicStats!.Value,
        (IWeaponGetter w, RecordField.Damage) => w.BasicStats!.Damage,
        (IAmmunitionGetter a, RecordField.Weight) => a.Weight,
        (IAmmunitionGetter a, RecordField.Value) => a.Value,
        (IAmmunitionGetter a, RecordField.Damage) => a.Damage,
        (IIngestibleGetter i, RecordField.Weight) => i.Weight,
        (IIngestibleGetter i, RecordField.Value) => i.Value,
        (IIngredientGetter i, RecordField.Weight) => i.Weight,
        (IIngredientGetter i, RecordField.Value) => i.Value,
        (IBookGetter b, RecordField.Weight) => b.Weight,
        (IBookGetter b, RecordField.Value) => b.Value,
        (IMiscItemGetter m, RecordField.Weight) => m.Weight,
        (IMiscItemGetter m, RecordField.Value) => m.Value,
        (ISoulGemGetter s, RecordField.Weight) => s.Weight,
        (ISoulGemGetter s, RecordField.Value) => s.Value,
        (IKeyGetter k, RecordField.Weight) => k.Weight,
        (IKeyGetter k, RecordField.Value) => k.Value,
        _ => throw new ArgumentOutOfRangeException(nameof(field)),
    };
}
