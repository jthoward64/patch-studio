// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

public sealed class EspWriterTests
{
    private static readonly ModKey Base = ModKey.FromFileName("Base.esm");
    private static readonly ModKey Late = ModKey.FromFileName("Aaa.esp");

    [Fact]
    public void WritesEveryEditKindAsOverridesWithMastersInLoadOrder()
    {
        using var tree = new TempTree();
        var (data, ids) = Modlist(tree);
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        var cuirass = ids.Cuirass;
        Edit[] edits =
        [
            new Edit(cuirass, new AddKeyword(new RuntimeKeyword("PS_Defined"))),
            new Edit(cuirass, new AddKeyword(new RuntimeKeyword("LateKeyword"))),
            new Edit(cuirass, new RemoveKeyword(new KeywordForm(ids.Heavy))),
            new Edit(cuirass, new AddNameTag(NameTagPosition.Suffix, "[Heavy]")),
            new Edit(cuirass, new SetField(RecordField.Weight, 12)),
            new Edit(cuirass, new SetField(RecordField.ArmorRating, 40)),
            new Edit(ids.List, new DistributeItem(cuirass, Level: 5)),
            new Edit(ids.Chest, new DistributeItem(cuirass, Count: 2)),
            new Edit(ids.FormList, new AddToFormList(cuirass)),
            new Edit(ids.Chest, new SetField(RecordField.Weight, 1)),
            new Edit(FormKey.Factory("000FFF:Base.esm"), new SetName("Ghost")),
        ];
        var records = resolver.Resolve(edits.Select(e => e.Target), [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(GameRelease.SkyrimSE, data.LoadOrder, GameLanguage.Of(data.Source));

        var plan = ExportPlan.For([(writer, [.. edits.Select(AppliedEdit.Manual)])], records);
        var result = ExportedTo.Folder(plan, records, modlist, tree.Path("out"), _ => "Studio");

        plan.Unexpressed.Select(e => e.Edit).ShouldBe([edits[9], edits[10]]);
        result.Files.ShouldBe(["Studio.esp"]);
        result.Problems.Count.ShouldBe(2);
        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Studio.esp"), SkyrimRelease.SkyrimSE);
        patch.ModHeader.MasterReferences.Select(m => m.Master).ShouldBe([Base, ModKey.FromFileName("Patch.esp"), Late]);
        var armor = patch.Armors.ShouldHaveSingleItem();
        armor.FormKey.ShouldBe(cuirass);
        armor.Name!.String.ShouldBe("Rusty Cuirass [Heavy]");
        armor.Weight.ShouldBe(12);
        armor.ArmorRating.ShouldBe(40);
        armor.Value.ShouldBe(125u);
        var defined = patch.Keywords.ShouldHaveSingleItem();
        defined.EditorID.ShouldBe("PS_Defined");
        armor.Keywords!.Select(k => k.FormKey).ShouldBe([defined.FormKey, ids.Light, ids.LateKeyword]);
        var entry = patch.LeveledItems.ShouldHaveSingleItem().Entries!.Select(e => e.Data!).Single(e => e.Reference.FormKey == cuirass);
        entry.Level.ShouldBe((short)5);
        patch.Containers.ShouldHaveSingleItem().Items!.Single(i => i.Item.Item.FormKey == cuirass).Item.Count.ShouldBe(2);
        patch.FormLists.ShouldHaveSingleItem().Items.Select(i => i.FormKey).ShouldContain(cuirass);
    }

    [Fact]
    public void KeywordsNoPluginDefinesTakeTheSameFormIdsInEditorIdOrderWhateverOrderTheyAreAddedIn()
    {
        using var tree = new TempTree();
        var (data, ids) = Modlist(tree);
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        var records = resolver.Resolve([ids.Cuirass], [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(GameRelease.SkyrimSE, data.LoadOrder, GameLanguage.Of(data.Source));
        Dictionary<string, FormKey> Exported(string folder, params string[] added)
        {
            Edit[] edits = [.. added.Select(k => new Edit(ids.Cuirass, new AddKeyword(new RuntimeKeyword(k))))];
            ExportedTo.Folder(ExportPlan.For([(writer, [.. edits.Select(AppliedEdit.Manual)])], records), records, modlist, tree.Path(folder), _ => "Studio");
            using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path($"{folder}/Studio.esp"), SkyrimRelease.SkyrimSE);
            return patch.Keywords.ToDictionary(k => k.EditorID!, k => k.FormKey);
        }

        var first = Exported("one", "PS_Gamma", "PS_Alpha", "PS_Beta");
        var second = Exported("two", "PS_Beta", "PS_Gamma", "PS_Alpha");

        second.ShouldBe(first, ignoreOrder: true);
        first.OrderBy(k => k.Value.ID).Select(k => k.Key).ShouldBe(["PS_Alpha", "PS_Beta", "PS_Gamma"]);
    }

    private sealed record Ids(FormKey Cuirass, FormKey Heavy, FormKey Light, FormKey LateKeyword, FormKey List, FormKey Chest, FormKey FormList);

    private static (GameData Data, Ids Ids) Modlist(TempTree tree)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(Base, SkyrimRelease.SkyrimSE);
        var heavy = master.Keywords.AddNew("ArmorHeavy");
        var light = master.Keywords.AddNew("ArmorLight");
        var cuirass = master.Armors.AddNew("IronCuirass");
        cuirass.Name = "Iron Cuirass";
        cuirass.Weight = 30;
        cuirass.Value = 125;
        cuirass.ArmorRating = 25;
        cuirass.Keywords = [heavy.ToLink(), light.ToLink()];
        var list = master.LeveledItems.AddNew("LItemArmor");
        list.Entries = [];
        var chest = master.Containers.AddNew("Chest");
        var formList = master.FormLists.AddNew("ArmorList");
        Write(tree, master, $"{mods}/Base/Base.esm");

        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        patch.Armors.GetOrAddAsOverride(cuirass).Name = "Rusty Cuirass";
        Write(tree, patch, $"{mods}/Patch/Patch.esp");

        var late = new SkyrimMod(Late, SkyrimRelease.SkyrimSE);
        var lateKeyword = late.Keywords.AddNew("LateKeyword");
        Write(tree, late, $"{mods}/Late/Aaa.esp");

        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Patch.esp\n*Aaa.esp\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Late\n+Patch\n+Base\n"));
        return (data, new Ids(cuirass.FormKey, heavy.FormKey, light.FormKey, lateKeyword.FormKey, list.FormKey, chest.FormKey, formList.FormKey));
    }

    private static void Write(TempTree tree, SkyrimMod mod, string path)
    {
        tree.Dir(Path.GetDirectoryName(path)!);
        mod.WriteToBinary(tree.Path(path));
    }
}
