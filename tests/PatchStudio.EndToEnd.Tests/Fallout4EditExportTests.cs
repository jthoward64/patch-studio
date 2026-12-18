// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>Each kind of Edit a project makes, written to a Fallout 4 plugin and read back.</summary>
public sealed class Fallout4EditExportTests
{
    public static TheoryData<string, RecordField, double> Fields { get; } = new()
    {
        { "Armor", RecordField.Weight, 12.5 }, { "Armor", RecordField.Value, 300 }, { "Armor", RecordField.ArmorRating, 42 },
        { "Weapon", RecordField.Weight, 9.5 }, { "Weapon", RecordField.Value, 250 }, { "Weapon", RecordField.Damage, 17 },
        { "Ammunition", RecordField.Weight, 0.5 }, { "Ammunition", RecordField.Value, 3 }, { "Ammunition", RecordField.Damage, 11 },
        { "Ingestible", RecordField.Weight, 0.25 }, { "Ingestible", RecordField.Value, 40 },
        { "Book", RecordField.Weight, 1 }, { "Book", RecordField.Value, 60 },
        { "MiscItem", RecordField.Weight, 2 }, { "MiscItem", RecordField.Value, 15 },
        { "Key", RecordField.Weight, 0 }, { "Key", RecordField.Value, 5 },
    };

    [Theory]
    [MemberData(nameof(Fields))]
    public void ASetFieldIsWrittenOnEveryKindThatHasIt(string kind, RecordField field, double value)
    {
        using var tree = new TempTree();
        var goods = new Fallout4Mod(ModKey.FromFileName("Goods.esp"), Fallout4Release.Fallout4);
        var record = Add(goods, kind);
        var session = Open(tree, goods);
        ListedRecord.Of(session, record.FormKey, kind);

        using var written = Export(tree, session, [new Edit(record.FormKey, new SetField(field, value))]);

        Read(written.EnumerateMajorRecords().Single(r => r.FormKey == record.FormKey), field).ShouldBe(value, 0.001);
    }

    [Fact]
    public void AnItemIsDistributedIntoLeveledListsContainersOutfitsAndNpcs()
    {
        using var tree = new TempTree();
        var goods = new Fallout4Mod(ModKey.FromFileName("Goods.esp"), Fallout4Release.Fallout4);
        var helmet = goods.Armors.AddNew("Helmet");
        var list = goods.LeveledItems.AddNew("LL_Helmets");
        var crate = goods.Containers.AddNew("Crate");
        var outfit = goods.Outfits.AddNew("GuardOutfit");
        var guard = goods.Npcs.AddNew("Guard");
        var session = Open(tree, goods);
        foreach (var (key, kind) in new[] { (helmet.FormKey, "Armor"), (list.FormKey, "LeveledItem"), (crate.FormKey, "Container"), (outfit.FormKey, "Outfit"), (guard.FormKey, "Npc") })
        {
            ListedRecord.Of(session, key, kind);
        }

        using var written = Export(tree, session,
        [
            new Edit(list.FormKey, new DistributeItem(helmet.FormKey, 5, 2)),
            new Edit(crate.FormKey, new DistributeItem(helmet.FormKey, 1, 3)),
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
        using var tree = new TempTree();
        var goods = new Fallout4Mod(ModKey.FromFileName("Goods.esp"), Fallout4Release.Fallout4);
        var old = goods.Keywords.AddNew("OldTag");
        var coat = goods.Armors.AddNew("Coat");
        coat.Name = "Old Coat";
        coat.Keywords = [new FormLink<IKeywordGetter>(old.FormKey)];
        var session = Open(tree, goods);
        ListedRecord.Of(session, coat.FormKey);

        using var written = Export(tree, session,
        [
            new Edit(coat.FormKey, new SetName("Coat")),
            new Edit(coat.FormKey, new AddNameTag(NameTagPosition.Prefix, "[Coat]")),
            new Edit(coat.FormKey, new RemoveKeyword(new KeywordForm(old.FormKey))),
            new Edit(coat.FormKey, new AddKeyword(new RuntimeKeyword("PS_Tested"))),
        ]);

        var armor = written.Armors.Single();
        armor.Name!.String.ShouldBe("[Coat] Coat");
        var defined = written.Keywords.ShouldHaveSingleItem();
        defined.EditorID.ShouldBe("PS_Tested");
        armor.Keywords!.Select(k => k.FormKey).ShouldBe([defined.FormKey]);
    }

    [Fact]
    public void AnExportedPluginImportsBackAsTheSameEdits()
    {
        using var tree = new TempTree();
        var goods = new Fallout4Mod(ModKey.FromFileName("Goods.esp"), Fallout4Release.Fallout4);
        var tag = goods.Keywords.AddNew("GoodsTag");
        var coat = goods.Armors.AddNew("Coat");
        var rifle = goods.Weapons.AddNew("Rifle");
        var crate = goods.Containers.AddNew("Crate");
        var session = Open(tree, goods);
        foreach (var (key, kind) in new[] { (coat.FormKey, "Armor"), (rifle.FormKey, "Weapon"), (crate.FormKey, "Container") })
        {
            ListedRecord.Of(session, key, kind);
        }
        Edit[] edits =
        [
            new Edit(coat.FormKey, new SetField(RecordField.ArmorRating, 30)),
            new Edit(rifle.FormKey, new SetField(RecordField.Damage, 24)),
            new Edit(rifle.FormKey, new SetField(RecordField.Value, 120)),
            new Edit(coat.FormKey, new AddKeyword(new KeywordForm(tag.FormKey))),
            new Edit(crate.FormKey, new DistributeItem(rifle.FormKey, 1, 2)),
        ];
        Export(tree, session, edits).Dispose();
        File.Copy(tree.Path("out/Out.esp"), tree.Path("game/Data/Out.esp"));

        var imported = EspImporter.Import(Session(tree, "Goods.esp", "Out.esp").Records, ModKey.FromFileName("Out.esp"), Project.Of([]));

        imported.Carried.ShouldBeEmpty();
        imported.Actions.Cast<AddRule>().Select(a => a.Rule).ShouldBe(edits.Select(Rule.For), ignoreOrder: true);
    }

    [Fact]
    public void ARecipesComponentsAndConditionsAreWrittenAndImportBackAsTheSameEdits()
    {
        using var tree = new TempTree();
        var goods = new Fallout4Mod(ModKey.FromFileName("Goods.esp"), Fallout4Release.Fallout4);
        var (steel, screw, gear) = (goods.MiscItems.AddNew("Steel"), goods.MiscItems.AddNew("Screw"), goods.MiscItems.AddNew("Gear"));
        var (armorer, gunNut) = (goods.Perks.AddNew("Armorer"), goods.Perks.AddNew("GunNut"));
        var recipe = goods.ConstructibleObjects.AddNew("Recipe");
        recipe.Components =
        [
            new ConstructibleObjectComponent { Component = steel.ToLink<IItemGetter>(), Count = 4 },
            new ConstructibleObjectComponent { Component = screw.ToLink<IItemGetter>(), Count = 1 },
        ];
        var perkData = new FunctionConditionData { Function = Condition.Function.HasPerk };
        perkData.ParameterOneRecord.SetTo(armorer.FormKey);
        recipe.Conditions.Add(new ConditionFloat { CompareOperator = CompareOperator.EqualTo, ComparisonValue = 1, Data = perkData });
        var session = Open(tree, goods);
        ListedRecord.Of(session, recipe.FormKey, "ConstructibleObject");
        var had = new RecordCondition("HasPerk", armorer.FormKey, "EqualTo", 1);
        var added = new RecordCondition("HasPerk", gunNut.FormKey, "EqualTo", 1);
        Edit[] edits =
        [
            new Edit(recipe.FormKey, new SetIngredient(steel.FormKey, 6)),
            new Edit(recipe.FormKey, new RemoveIngredient(screw.FormKey)),
            new Edit(recipe.FormKey, new SetIngredient(gear.FormKey, 2)),
            new Edit(recipe.FormKey, new RemoveCondition(had)),
            new Edit(recipe.FormKey, new AddCondition(added)),
        ];

        using (var written = Export(tree, session, edits))
        {
            var made = written.ConstructibleObjects.Single();
            made.Components!.Select(c => (c.Component.FormKey, c.Count)).ShouldBe([(steel.FormKey, 6u), (gear.FormKey, 2u)]);
            var condition = made.Conditions.ShouldHaveSingleItem().ShouldBeAssignableTo<IConditionFloatGetter>()!;
            condition.Data.ShouldBeAssignableTo<IFunctionConditionDataGetter>()!.ParameterOneRecord.FormKey.ShouldBe(gunNut.FormKey);
        }
        File.Copy(tree.Path("out/Out.esp"), tree.Path("game/Data/Out.esp"));

        var imported = EspImporter.Import(Session(tree, "Goods.esp", "Out.esp").Records, ModKey.FromFileName("Out.esp"), Project.Of([]));

        imported.Carried.ShouldBeEmpty();
        imported.Actions.Cast<AddRule>().Select(a => a.Rule).ShouldBe(edits.Select(Rule.For), ignoreOrder: true);
    }

    // a game folder of an empty Fallout4.esm and the plugin given
    private static ProjectSession Open(TempTree tree, Fallout4Mod plugin)
    {
        tree.Dir("game/Data");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        plugin.WriteToBinary(tree.Path($"game/Data/{plugin.ModKey.FileName}"));
        return Session(tree, plugin.ModKey.FileName);
    }

    // a fresh project over the game folder with these plugins active, in order
    private static ProjectSession Session(TempTree tree, params string[] plugins)
    {
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", string.Concat(plugins.Select(p => $"*{p}\n")))));
        return new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), tree.Path("project"), BuiltPatchers.All);
    }

    private static IFallout4ModDisposableGetter Export(TempTree tree, ProjectSession session, IReadOnlyList<Edit> edits)
    {
        session.Do([.. edits.Select(e => new AddRule(e))]).Problems.ShouldBeEmpty();
        var result = session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");
        result.Problems.ShouldBeEmpty();
        return Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
    }

    private static Fallout4MajorRecord Add(Fallout4Mod mod, string kind) => kind switch
    {
        "Armor" => mod.Armors.AddNew("Thing"),
        "Weapon" => mod.Weapons.AddNew("Thing"),
        "Ammunition" => mod.Ammunitions.AddNew("Thing"),
        "Ingestible" => mod.Ingestibles.AddNew("Thing"),
        "Book" => mod.Books.AddNew("Thing"),
        "MiscItem" => mod.MiscItems.AddNew("Thing"),
        "Key" => mod.Keys.AddNew("Thing"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    private static double Read(IMajorRecordGetter record, RecordField field) => (record, field) switch
    {
        (IArmorGetter a, RecordField.Weight) => a.Weight,
        (IArmorGetter a, RecordField.Value) => a.Value,
        (IArmorGetter a, RecordField.ArmorRating) => a.ArmorRating,
        (IWeaponGetter w, RecordField.Weight) => w.Weight,
        (IWeaponGetter w, RecordField.Value) => w.Value,
        (IWeaponGetter w, RecordField.Damage) => w.BaseDamage,
        (IAmmunitionGetter a, RecordField.Weight) => a.Weight,
        (IAmmunitionGetter a, RecordField.Value) => a.Value,
        (IAmmunitionGetter a, RecordField.Damage) => a.Damage,
        (IIngestibleGetter i, RecordField.Weight) => i.Weight,
        (IIngestibleGetter i, RecordField.Value) => i.Value,
        (IBookGetter b, RecordField.Weight) => b.Weight,
        (IBookGetter b, RecordField.Value) => b.Value,
        (IMiscItemGetter m, RecordField.Weight) => m.Weight,
        (IMiscItemGetter m, RecordField.Value) => m.Value,
        (IKeyGetter k, RecordField.Weight) => k.Weight,
        (IKeyGetter k, RecordField.Value) => k.Value,
        _ => throw new ArgumentOutOfRangeException(nameof(field)),
    };
}
