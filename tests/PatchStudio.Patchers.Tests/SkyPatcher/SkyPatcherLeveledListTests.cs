// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.SkyPatcher;

public sealed class SkyPatcherLeveledListTests
{
    private const string Folder = "SKSE/Plugins/SkyPatcher/leveledList";

    [Fact]
    public void WritesAnItemGivenALeveledNpcListAsSkyPatcherReadsItBack()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var bandit = master.Npcs.AddNew("Bandit");
        var list = master.LeveledNpcs.AddNew("LCharBandit");
        var modlist = Modlist(master);
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        var records = new Dictionary<FormKey, IRecordContext> { [list.FormKey] = modlist.Context(list) };
        Edit[] edits = [new Edit(list.FormKey, new DistributeItem(bandit.FormKey, 5, 2))];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.Write(new WriteRequest(edits, records, modlist, output.Root, "Bandits", "Bandits", master.ModKey)).Problems.ShouldBeEmpty();

        const string File = $"{Folder}/Bandits/Skyrim.esm.ini";
        output.Lines(File).Skip(1).ShouldBe([$"filterByLLNPCs={Pipe(list.FormKey)}:addToLLs={Pipe(bandit.FormKey)}~5~2"]);
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        Changes(modlist, list).ShouldBe([edits[0].Change]);
    }

    [Fact]
    public void EachFlagSwitchSetsTheWholeFlagByteAndTheLastOnWins()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var loot = master.LeveledItems.AddNew("Loot");
        loot.Flags = LeveledItem.Flag.SpecialLoot | LeveledItem.Flag.UseAll;
        var gems = master.LeveledItems.AddNew("Gems");
        var bandits = master.LeveledNpcs.AddNew("Bandits");
        var cleared = master.LeveledItems.AddNew("Cleared");
        cleared.Flags = LeveledItem.Flag.CalculateForEachItemInCount;
        var modlist = Modlist(master);
        modlist.Files[$"{Folder}/a.ini"] = string.Join('\n',
            $"filterByLLs={Pipe(loot.FormKey)}:calcForLevel= True ",
            $"filterByLLs={Pipe(gems.FormKey)}:calcUseAll=yes:calcEachItem=on:calcForLevel=off",
            $"filterByLLNPCs={Pipe(bandits.FormKey)}:calcLevelAndEachItem=1:calcUseAll=NO",
            $"filterByLLs={Pipe(cleared.FormKey)}:calcForLevel=true:clearFlags=x");

        Changes(modlist, loot).ShouldBe([On(RecordFlagKind.CalculateFromAllLevels), Off(RecordFlagKind.UseAll), Off(RecordFlagKind.SpecialLoot)], ignoreOrder: true);
        Changes(modlist, gems).ShouldBe([On(RecordFlagKind.UseAll)]);
        Changes(modlist, bandits).ShouldBe([On(RecordFlagKind.CalculateFromAllLevels), On(RecordFlagKind.CalculateForEachItem)], ignoreOrder: true);
        Changes(modlist, cleared).ShouldBe([Off(RecordFlagKind.CalculateForEachItem)]);
    }

    [Fact]
    public void ChanceOfNoneIsReadAsStoulAndHeldTo100AndChanceGlobalTakesAGlobalOrNull()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var global = new GlobalShort(master) { EditorID = "LootChance" };
        master.Globals.Add(global);
        var keyword = master.Keywords.AddNew("NotAGlobal");
        var lists = Enumerable.Range(0, 7).Select(i => master.LeveledItems.AddNew($"L{i}")).ToList();
        lists[6].Global.SetTo(global);
        var modlist = Modlist(master);
        modlist.Files[$"{Folder}/a.ini"] = string.Join('\n',
            $"filterByLLs={Pipe(lists[0].FormKey)}:chanceNone= 35x",
            $"filterByLLs={Pipe(lists[1].FormKey)}:chanceNone=250",
            $"filterByLLs={Pipe(lists[2].FormKey)}:chanceNone=-5",
            $"filterByLLs={Pipe(lists[3].FormKey)}:chanceNone=70000",
            $"filterByLLs={Pipe(lists[4].FormKey)}:chanceNone=none:chanceGlobal=LootChance",
            $"filterByLLs={Pipe(lists[5].FormKey)}:chanceGlobal={Pipe(keyword.FormKey)}",
            $"filterByLLs={Pipe(lists[6].FormKey)}:chanceGlobal=NULL");

        Changes(modlist, lists[0]).ShouldBe([new SetField(RecordField.ChanceNone, 35)]);
        Changes(modlist, lists[1]).ShouldBe([new SetField(RecordField.ChanceNone, 100)]);
        Changes(modlist, lists[2]).ShouldBeEmpty();
        Changes(modlist, lists[3]).ShouldBeEmpty();
        Changes(modlist, lists[4]).ShouldBe([new SetLink(RecordLink.ChanceGlobal, global.FormKey)]);
        Changes(modlist, lists[5]).ShouldBeEmpty();
        Changes(modlist, lists[6]).ShouldBe([new SetLink(RecordLink.ChanceGlobal, null)]);
    }

    [Fact]
    public void WritesAChanceOfNoneAndGlobalAsSkyPatcherReadsThemBack()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var global = new GlobalFloat(master) { EditorID = "LootChance" };
        master.Globals.Add(global);
        var list = master.LeveledItems.AddNew("Loot");
        var modlist = Modlist(master);
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        var records = new Dictionary<FormKey, IRecordContext> { [list.FormKey] = modlist.Context(list) };
        Change[] changes = [new SetField(RecordField.ChanceNone, 40), new SetLink(RecordLink.ChanceGlobal, global.FormKey)];
        Edit[] edits = [.. changes.Select(c => new Edit(list.FormKey, c))];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.Write(new WriteRequest(edits, records, modlist, output.Root, "Loot", "Loot", master.ModKey)).Problems.ShouldBeEmpty();

        const string File = $"{Folder}/Loot/Skyrim.esm.ini";
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        Changes(modlist, list).ShouldBe(changes, ignoreOrder: true);
    }

    [Fact]
    public void RemovalsReadTheirBoundsAsSplitRelationNumberAndStoulDoAndADroppedBoundDropsTheEntry()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var sword = master.Weapons.AddNew("Sword");
        var list = master.LeveledItems.AddNew("Loot");
        var modlist = Modlist(master);
        string[] entries =
        [
            $"{Pipe(sword.FormKey)}",
            $"{Pipe(sword.FormKey)}~5",
            $"{Pipe(sword.FormKey)}~lvl>=5~ == 2",
            $"{Pipe(sword.FormKey)}~none~<3",
            $"{Pipe(sword.FormKey)}~>9x",
            $"{Pipe(sword.FormKey)}~<0",
            $"{Pipe(sword.FormKey)}~<=70000",
            $"{Pipe(sword.FormKey)}~x5",
            "Missing.esp|800",
        ];
        modlist.Files[$"{Folder}/a.ini"] = $"filterByLLs={Pipe(list.FormKey)}:removeFromLLs={string.Join(',', entries)}";

        Changes(modlist, list).ShouldBe(
        [
            new RemoveItem(sword.FormKey),
            new RemoveItem(sword.FormKey, 5, 5),
            new RemoveItem(sword.FormKey, 5, null, 2, 2),
            new RemoveItem(sword.FormKey, MaxCount: 2),
            new RemoveItem(sword.FormKey, 10),
        ]);
    }

    [Fact]
    public void ALinesRemovalsClearAdditionsAndAdditionsOnceApplyInSkyPatchersOrderToTheListAsWritten()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var sword = master.Weapons.AddNew("Sword");
        var axe = master.Weapons.AddNew("Axe");
        var bow = master.Weapons.AddNew("Bow");
        var loot = master.LeveledItems.AddNew("Loot");
        loot.Entries = [Entry(sword, 1, 1), Entry(sword, 6, 2), Entry(axe, 3, 1)];
        var cleared = master.LeveledItems.AddNew("Cleared");
        cleared.Entries = [Entry(sword, 1, 1)];
        var modlist = Modlist(master);
        modlist.Files[$"{Folder}/a.ini"] = string.Join('\n',
            $"filterByLLs={Pipe(loot.FormKey)}:addOnceToLLs={Pipe(axe.FormKey)}~2,{Pipe(bow.FormKey)}~4~3:removeFromLLs={Pipe(sword.FormKey)}~>=5",
            $"filterByLLs={Pipe(loot.FormKey)}:addOnceToLLs={Pipe(bow.FormKey)}~9",
            $"filterByLLs={Pipe(cleared.FormKey)}:addToLLs={Pipe(bow.FormKey)}:clear=true");

        Entries(modlist, loot).ShouldBe([(sword.FormKey, 1, 1), (axe.FormKey, 3, 1), (bow.FormKey, 4, 3)]);
        Entries(modlist, cleared).ShouldBe([(bow.FormKey, 1, 1)]);
    }

    [Fact]
    public void WritesAnAdditionOnceAsSkyPatcherReadsItBackAndRefusesAChanceOfNone()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var sword = master.Weapons.AddNew("Sword");
        var axe = master.Weapons.AddNew("Axe");
        var list = master.LeveledItems.AddNew("Loot");
        var modlist = Modlist(master);
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        var records = new Dictionary<FormKey, IRecordContext> { [list.FormKey] = modlist.Context(list) };
        Change[] changes = [new DistributeItem(sword.FormKey, 2, 1, Once: true), new DistributeItem(axe.FormKey, 3)];
        Edit[] edits = [.. changes.Select(c => new Edit(list.FormKey, c))];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.CanExpress(new Edit(list.FormKey, new DistributeItem(sword.FormKey, ChanceNone: 5)), records[list.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(list.FormKey, new RemoveItem(sword.FormKey)), records[list.FormKey]).ShouldBeFalse();
        writer.Write(new WriteRequest(edits, records, modlist, output.Root, "Loot", "Loot", master.ModKey)).Problems.ShouldBeEmpty();

        const string File = $"{Folder}/Loot/Skyrim.esm.ini";
        output.Lines(File).Skip(1).ShouldBe([$"filterByLLs={Pipe(list.FormKey)}:addOnceToLLs={Pipe(sword.FormKey)}~2~1:addToLLs={Pipe(axe.FormKey)}~3~1"]);
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        Changes(modlist, list).ShouldBe([changes[1], changes[0]]);
    }

    private static LeveledItemEntry Entry(IItemGetter item, short level, short count) =>
        new() { Data = new LeveledItemEntryData { Reference = item.ToLink(), Level = level, Count = count } };

    // the list's entries once a plugin written from the rules' Edits overrides it
    private static IEnumerable<(FormKey, int, int)> Entries(TestModlist modlist, LeveledItem list)
    {
        var context = modlist.Context(list);
        var edits = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(context);
        var patched = (ILeveledItemGetter)PatchStudio.Core.Export.EditPreview.Of(context, edits, modlist);
        return patched.Entries!.Select(e => (e.Data!.Reference.FormKey, (int)e.Data.Level, (int)e.Data.Count));
    }

    private static SetRecordFlag On(RecordFlagKind flag) => new(flag, true);

    private static SetRecordFlag Off(RecordFlagKind flag) => new(flag, false);

    private static TestModlist Modlist(SkyrimMod master)
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableLeveledListPatching=1\n";
        return modlist;
    }

    // what the installed rules do to the record, in order
    private static IEnumerable<Change> Changes(TestModlist modlist, ISkyrimMajorRecordGetter record) =>
        BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(modlist.Context(record)).Select(e => e.Change);

    private static string Pipe(FormKey key) => $"Skyrim.esm|{key.ID:X}";
}
