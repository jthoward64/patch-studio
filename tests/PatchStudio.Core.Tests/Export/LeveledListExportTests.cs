// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;
using Fo4 = Mutagen.Bethesda.Fallout4;
using Sk = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Tests.Export;

public sealed class LeveledListExportTests
{
    [Fact]
    public void AddsToSkyrimLeveledNpcAndSpellLists()
    {
        using var tree = new TempTree();
        var master = new Sk.SkyrimMod(ModKey.FromFileName("Base.esm"), Sk.SkyrimRelease.SkyrimSE);
        var bandit = master.Npcs.AddNew("Bandit");
        var flames = master.Spells.AddNew("Flames");
        var npcs = master.LeveledNpcs.AddNew("LCharBandit");
        var spells = master.LeveledSpells.AddNew("LSpellFire");
        Edit[] edits =
        [
            new Edit(npcs.FormKey, new DistributeItem(bandit.FormKey, Level: 4, Count: 2)),
            new Edit(spells.FormKey, new DistributeItem(flames.FormKey, Level: 9)),
        ];

        using var patch = Export(tree, master, GameRelease.SkyrimSE, edits);

        var npcEntry = ((Sk.ISkyrimModGetter)patch).LeveledNpcs.ShouldHaveSingleItem().Entries!.ShouldHaveSingleItem().Data!;
        (npcEntry.Reference.FormKey, npcEntry.Level, npcEntry.Count).ShouldBe((bandit.FormKey, (short)4, (short)2));
        var spellEntry = ((Sk.ISkyrimModGetter)patch).LeveledSpells.ShouldHaveSingleItem().Entries!.ShouldHaveSingleItem().Data!;
        (spellEntry.Reference.FormKey, spellEntry.Level, spellEntry.Count).ShouldBe((flames.FormKey, (short)9, (short)1));
    }

    [Fact]
    public void ALeveledListEntryAddedWithANegativeLevelAndCountReadsInTheEditorAsTheExportedPluginReadsBack()
    {
        using var tree = new TempTree();
        var master = new Sk.SkyrimMod(ModKey.FromFileName("Base.esm"), Sk.SkyrimRelease.SkyrimSE);
        var sword = master.Weapons.AddNew("Sword");
        var list = master.LeveledItems.AddNew("LItem");
        Edit[] edits = [new Edit(list.FormKey, new DistributeItem(sword.FormKey, Level: -1, Count: -2))];

        using var patch = Export(tree, master, GameRelease.SkyrimSE, edits);

        var exported = ((Sk.ISkyrimModGetter)patch).LeveledItems.ShouldHaveSingleItem();
        var data = GameData.Load(DataSource.FromGameData(GameRelease.SkyrimSE, tree.Path("game"), tree.Path("plugins.txt")));
        var modlist = new ModlistContext(data, new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE)).Catalog(RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Keyword")));
        var kind = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "LeveledItem");
        var read = modlist.ContextOf(exported, kind, patch.ModKey).Items.ShouldNotBeNull();
        read.ShouldBe([new RecordItem(sword.FormKey, 65535, 65534)]);
        EffectiveContext.Of(modlist.ContextOf(list, kind, master.ModKey), [.. edits], modlist).Items.ShouldBe(read);
    }

    [Fact]
    public void AddsToFallout4LeveledNpcLists()
    {
        using var tree = new TempTree();
        var master = new Fo4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fo4.Fallout4Release.Fallout4);
        var raider = master.Npcs.AddNew("Raider");
        var npcs = master.LeveledNpcs.AddNew("LCharRaider");

        using var patch = Export(tree, master, GameRelease.Fallout4, [new Edit(npcs.FormKey, new DistributeItem(raider.FormKey, Level: 7))]);

        var entry = ((Fo4.IFallout4ModGetter)patch).LeveledNpcs.ShouldHaveSingleItem().Entries!.ShouldHaveSingleItem().Data!;
        (entry.Reference.FormKey, entry.Level, entry.Count).ShouldBe((raider.FormKey, (short)7, (short)1));
    }

    [Fact]
    public void WritesSkyrimLeveledListsChanceOfNoneGlobalAndFlagsAsBitsOfTheirFlagByte()
    {
        using var tree = new TempTree();
        var master = new Sk.SkyrimMod(ModKey.FromFileName("Base.esm"), Sk.SkyrimRelease.SkyrimSE);
        var chance = new Sk.GlobalShort(master) { EditorID = "Chance", Data = 50 };
        master.Globals.Add(chance);
        var items = master.LeveledItems.AddNew("LItem");
        items.Flags = Sk.LeveledItem.Flag.SpecialLoot;
        var npcs = master.LeveledNpcs.AddNew("LChar");
        var spells = master.LeveledSpells.AddNew("LSpell");
        Edit[] edits =
        [
            new Edit(items.FormKey, new SetField(RecordField.ChanceNone, 35)),
            new Edit(items.FormKey, new SetLink(RecordLink.ChanceGlobal, chance.FormKey)),
            new Edit(items.FormKey, new SetRecordFlag(RecordFlagKind.SpecialLoot, false)),
            new Edit(items.FormKey, new SetRecordFlag(RecordFlagKind.CalculateFromAllLevels, true)),
            new Edit(npcs.FormKey, new SetRecordFlag(RecordFlagKind.UseAll, true)),
            new Edit(npcs.FormKey, new SetField(RecordField.ChanceNone, 250)),
            new Edit(spells.FormKey, new SetRecordFlag(RecordFlagKind.CalculateForEachItem, true)),
        ];

        using var patch = Export(tree, master, GameRelease.SkyrimSE, edits);

        var mod = (Sk.ISkyrimModGetter)patch;
        var item = mod.LeveledItems.ShouldHaveSingleItem();
        item.Flags.ShouldBe(Sk.LeveledItem.Flag.CalculateFromAllLevelsLessThanOrEqualPlayer);
        item.Global.FormKey.ShouldBe(chance.FormKey);
        Math.Round(item.ChanceNone.Value * 100).ShouldBe(35);
        var npc = mod.LeveledNpcs.ShouldHaveSingleItem();
        ((int)npc.Flags).ShouldBe(4);
        Math.Round(npc.ChanceNone.Value * 100).ShouldBe(100);
        mod.LeveledSpells.ShouldHaveSingleItem().Flags.ShouldBe(Sk.LeveledSpell.Flag.CalculateForEachItemInCount);
    }

    [Fact]
    public void WritesEveryChanceOfNoneAsTheByteItIs()
    {
        using var tree = new TempTree();
        var master = new Sk.SkyrimMod(ModKey.FromFileName("Base.esm"), Sk.SkyrimRelease.SkyrimSE);
        var lists = Enumerable.Range(0, 101).Select(i => master.LeveledItems.AddNew($"L{i}")).ToList();

        using var patch = Export(tree, master, GameRelease.SkyrimSE, [.. lists.Select((l, i) => new Edit(l.FormKey, new SetField(RecordField.ChanceNone, i)))]);

        var bytes = File.ReadAllBytes(tree.Path("out/Studio.esp"));
        var written = Enumerable.Range(0, bytes.Length - 6)
            .Where(i => bytes[i] == 'L' && bytes[i + 1] == 'V' && bytes[i + 2] == 'L' && bytes[i + 3] == 'D' && bytes[i + 4] == 1 && bytes[i + 5] == 0)
            .Select(i => (int)bytes[i + 6]);
        written.Order().ShouldBe(Enumerable.Range(0, 101));
    }

    [Fact]
    public void WritesFallout4LeveledListsMaxCountAndFlags()
    {
        using var tree = new TempTree();
        var master = new Fo4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fo4.Fallout4Release.Fallout4);
        var items = master.LeveledItems.AddNew("LL_Loot");
        items.Flags = Fo4.LeveledItem.Flag.CalculateForEachItemInCount;

        using var patch = Export(tree, master, GameRelease.Fallout4,
        [
            new Edit(items.FormKey, new SetRecordFlag(RecordFlagKind.CalculateForEachItem, false)),
            new Edit(items.FormKey, new SetRecordFlag(RecordFlagKind.UseAll, true)),
            new Edit(items.FormKey, new SetField(RecordField.MaxCount, 3)),
            new Edit(items.FormKey, new SetField(RecordField.ChanceNone, 20)),
        ]);

        var item = ((Fo4.IFallout4ModGetter)patch).LeveledItems.ShouldHaveSingleItem();
        item.Flags.ShouldBe(Fo4.LeveledItem.Flag.UseAll);
        item.MaxCount.ShouldBe((byte)3);
        Math.Round(item.ChanceNone.Value * 100).ShouldBe(20);
    }

    [Fact]
    public void TakesOutClearsAndAddsOnceInTheOrderOfTheEditsAndAFallout4EntryKeepsItsChanceOfNone()
    {
        using var tree = new TempTree();
        var master = new Fo4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fo4.Fallout4Release.Fallout4);
        var gun = master.Weapons.AddNew("Gun");
        var vest = master.Armors.AddNew("Vest");
        var loot = master.LeveledItems.AddNew("LL_Loot");
        loot.Entries = [Entry(gun, 1, 1), Entry(gun, 6, 2), Entry(vest, 3, 1)];
        var cleared = master.LeveledItems.AddNew("LL_Cleared");
        cleared.Entries = [Entry(gun, 1, 1)];
        Edit[] edits =
        [
            new Edit(loot.FormKey, new RemoveItem(gun.FormKey, MinLevel: 5)),
            new Edit(loot.FormKey, new DistributeItem(vest.FormKey, 9, Once: true)),
            new Edit(loot.FormKey, new DistributeItem(gun.FormKey, 4, Once: true)),
            new Edit(loot.FormKey, new DistributeItem(gun.FormKey, 7, ChanceNone: 30)),
            new Edit(cleared.FormKey, new DistributeItem(vest.FormKey)),
            new Edit(cleared.FormKey, new ClearItems()),
            new Edit(cleared.FormKey, new DistributeItem(gun.FormKey, 2)),
        ];

        using var patch = Export(tree, master, GameRelease.Fallout4, edits);

        var lists = ((Fo4.IFallout4ModGetter)patch).LeveledItems.ToDictionary(l => l.FormKey);
        static IEnumerable<(FormKey, short, double)> Entries(Fo4.ILeveledItemGetter list) =>
            list.Entries!.Select(e => (e.Data!.Reference.FormKey, e.Data.Level, Math.Round(e.Data.ChanceNone.Value * 100)));
        Entries(lists[loot.FormKey]).ShouldBe([(gun.FormKey, (short)1, 0), (vest.FormKey, (short)3, 0), (gun.FormKey, (short)7, 30)]);
        Entries(lists[cleared.FormKey]).ShouldBe([(gun.FormKey, (short)2, 0)]);
    }

    [Fact]
    public void ASkyrimEntryCannotCarryAChanceOfNone()
    {
        var skyrim = Core.Export.RecordMutators.For(GameRelease.SkyrimSE);
        var master = new Sk.SkyrimMod(ModKey.FromFileName("Base.esm"), Sk.SkyrimRelease.SkyrimSE);
        var list = master.LeveledItems.AddNew("LItem");

        skyrim.HasEntryChances(list).ShouldBeFalse();
    }

    private static Fo4.LeveledItemEntry Entry(Fo4.IItemGetter item, short level, short count) =>
        new() { Data = new Fo4.LeveledItemEntryData { Reference = item.ToLink(), Level = level, Count = count } };

    // the edits exported to a plugin of their own over a game holding only the master, all of them carried but those left out
    internal static IModDisposeGetter Export(TempTree tree, IMod master, GameRelease release, IReadOnlyList<Edit> edits, params Edit[] left)
    {
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Base.esm"));
        tree.File("plugins.txt", "*Base.esm\n");
        var data = GameData.Load(DataSource.FromGameData(release, tree.Path("game"), tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(release));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        var records = resolver.Resolve(edits.Select(e => e.Target), [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(release, data.LoadOrder, GameLanguage.Of(data.Source));
        var plan = ExportPlan.For([(writer, [.. edits.Select(AppliedEdit.Manual)])], records);
        var result = ExportedTo.Folder(plan, records, modlist, tree.Path("out"), _ => "Studio");
        plan.Unexpressed.Select(e => e.Edit).ShouldBe(left);
        result.Problems.Select(p => p.ShouldBeOfType<Unexpressible>().Edit).ShouldBe(left);
        return ModFactory.ImportGetter(new ModPath(tree.Path("out/Studio.esp")), release);
    }
}
