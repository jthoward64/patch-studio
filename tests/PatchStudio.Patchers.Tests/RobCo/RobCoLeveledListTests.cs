// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.RobCo;

/// <summary>RobCo Patcher's leveled list folder as object_leveledLists.cpp applies it.</summary>
public sealed class RobCoLeveledListTests
{
    private const string Folder = "F4SE/Plugins/RobCo_Patcher/leveledList";

    private readonly Fallout4Mod _master = new(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
    private readonly TestModlist _modlist;

    public RobCoLeveledListTests()
    {
        _modlist = new TestModlist(GameRelease.Fallout4, _master);
        _modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableLeveledListPatching=1\n";
    }

    [Fact]
    public void FlagSwitchesTakeOnlyYesOrTrueAndUseAllTakesAStrictCountUpTo127()
    {
        var lists = Enumerable.Range(0, 5).Select(i => _master.LeveledItems.AddNew($"L{i}")).ToList();
        lists[0].Flags = LeveledItem.Flag.UseAll;
        _modlist.Files[$"{Folder}/a.ini"] = string.Join('\n',
            $"filterByLLs={Pipe(lists[0])}:calcForLevel= tr ue",
            $"filterByLLs={Pipe(lists[1])}:calcEachItem=True:calcLevelAndEachItem=yes",
            $"filterByLLs={Pipe(lists[2])}:calcForLevel=true:calcUseAll=+3",
            $"filterByLLs={Pipe(lists[3])}:calcUseAll=true",
            $"filterByLLs={Pipe(lists[4])}:calcUseAll=128");

        Changes(lists[0]).ShouldBe([On(RecordFlagKind.CalculateFromAllLevels), Off(RecordFlagKind.UseAll)], ignoreOrder: true);
        Changes(lists[1]).ShouldBe([On(RecordFlagKind.CalculateFromAllLevels), On(RecordFlagKind.CalculateForEachItem)], ignoreOrder: true);
        Changes(lists[2]).ShouldBe([On(RecordFlagKind.UseAll), new SetField(RecordField.MaxCount, 3)], ignoreOrder: true);
        Changes(lists[3]).ShouldBeEmpty();
        Changes(lists[4]).ShouldBeEmpty();
    }

    [Fact]
    public void ARemovalTakesOutWhatItsLevelBoundPassesThenWhatItsCountBoundPassesAndAnUnreadBoundIsNone()
    {
        var gun = _master.Weapons.AddNew("Gun");
        var vest = _master.Armors.AddNew("Vest");
        var list = _master.LeveledItems.AddNew("Loot");
        list.Entries = [Entry(gun, 1, 1), Entry(gun, 6, 1), Entry(gun, 2, 4), Entry(gun, 3, 2), Entry(vest, 9, 9)];
        var other = _master.LeveledItems.AddNew("Other");
        other.Entries = [Entry(gun, 1, 1), Entry(gun, 6, 1), Entry(vest, 2, 1)];
        _modlist.Files[$"{Folder}/a.ini"] = string.Join('\n',
            $"filterByLLs={Pipe(list)}:removeFromLLs={Pipe(gun)}~>4~>3",
            $"filterByLLs={Pipe(other)}:removeFromLLs={Pipe(gun)}~6x~ x :clear=yes:addToLLs={Pipe(vest)}~1~1~0");

        Changes(list).ShouldBe([new RemoveItem(gun.FormKey, 5), new RemoveItem(gun.FormKey, MinCount: 4)]);
        Entries(list).ShouldBe([(gun.FormKey, 1, 1, 0), (gun.FormKey, 3, 2, 0), (vest.FormKey, 9, 9, 0)]);
        Changes(other).ShouldBe([new RemoveItem(gun.FormKey), new ClearItems(), new DistributeItem(vest.FormKey)]);
        Entries(other).ShouldBe([(vest.FormKey, 1, 1, 0)]);
    }

    [Fact]
    public void ARemovalsValueIsCutAfterItsFirstEqualsSign()
    {
        var gun = _master.Weapons.AddNew("Gun");
        var list = _master.LeveledItems.AddNew("Loot");
        _modlist.Files[$"{Folder}/a.ini"] = $"filterByLLs={Pipe(list)}:removeFromLLs={Pipe(gun)}~>=5";

        Changes(list).ShouldBeEmpty();
    }

    [Fact]
    public void AnAdditionCarriesItsChanceOfNoneFrom0To100AndOneRobCoRefusesAddsNothing()
    {
        var gun = _master.Weapons.AddNew("Gun");
        var list = _master.LeveledItems.AddNew("Loot");
        _modlist.Files[$"{Folder}/a.ini"] =
            $"filterByLLs={Pipe(list)}:addToLLs={Pipe(gun)}~4~2~25,{Pipe(gun)}~-1~1~0,{Pipe(gun)}~1~1~120,{Pipe(gun)}~1~1~-3,{Pipe(gun)}~40000~1~0,{Pipe(gun)}~1~1~200";

        var layer = BuiltPatchers.Open("robco", _modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Rules.ShouldHaveSingleItem().Changes.ShouldBe(
        [
            new DistributeItem(gun.FormKey, 4, 2, ChanceNone: 25),
            new FrameworkAction("robco", "addToLLs", $"{Pipe(gun)}~1~1~120"),
            new FrameworkAction("robco", "addToLLs", $"{Pipe(gun)}~1~1~-3"),
            new FrameworkAction("robco", "addToLLs", $"{Pipe(gun)}~40000~1~0"),
        ]);
        var context = _modlist.Context(list);
        var patched = (ILeveledItemGetter)PatchStudio.Core.Export.EditPreview.Of(context, [.. layer.Expand(context).Select(e => e.Edit)], _modlist);
        Math.Round(patched.Entries!.ShouldHaveSingleItem().Data!.ChanceNone.Value * 100).ShouldBe(25);
    }

    [Fact]
    public void WritesAChanceOfNoneAsRobCoReadsItBackAndRefusesAnAdditionOnce()
    {
        var gun = _master.Weapons.AddNew("Gun");
        var list = _master.LeveledItems.AddNew("Loot");
        var writer = BuiltPatchers.Open("robco", _modlist).Writers.ShouldHaveSingleItem();
        var records = new Dictionary<FormKey, IRecordContext> { [list.FormKey] = _modlist.Context(list) };
        Edit[] edits = [new Edit(list.FormKey, new DistributeItem(gun.FormKey, 3, 1, ChanceNone: 40))];
        using var output = new TempTree();

        writer.CanExpress(edits[0], records[list.FormKey]).ShouldBeTrue();
        writer.CanExpress(new Edit(list.FormKey, new DistributeItem(gun.FormKey, Once: true)), records[list.FormKey]).ShouldBeFalse();
        writer.Write(new WriteRequest(edits, records, _modlist, output.Root, "Loot", "Loot", _master.ModKey)).Problems.ShouldBeEmpty();

        const string File = $"{Folder}/Loot/Fallout4.esm.ini";
        output.Lines(File).Skip(1).ShouldBe([$"filterByLLs={Pipe(list)}:addToLLs={Pipe(gun)}~3~1~40"]);
        _modlist.Files[File] = string.Join('\n', output.Lines(File));
        Changes(list).ShouldBe([edits[0].Change]);
    }

    private static LeveledItemEntry Entry(IItemGetter item, short level, short count) =>
        new() { Data = new LeveledItemEntryData { Reference = item.ToLink(), Level = level, Count = count } };

    // the list's entries once a plugin written from the rules' Edits overrides it
    private IEnumerable<(FormKey, int, int, double)> Entries(LeveledItem list)
    {
        var context = _modlist.Context(list);
        var edits = BuiltPatchers.Open("robco", _modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(context);
        var patched = (ILeveledItemGetter)PatchStudio.Core.Export.EditPreview.Of(context, edits, _modlist);
        return patched.Entries!.Select(e => (e.Data!.Reference.FormKey, (int)e.Data.Level, (int)e.Data.Count, Math.Round(e.Data.ChanceNone.Value * 100)));
    }

    private static SetRecordFlag On(RecordFlagKind flag) => new(flag, true);

    private static SetRecordFlag Off(RecordFlagKind flag) => new(flag, false);

    private static string Pipe(Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter record) => $"{record.FormKey.ModKey.FileName}|{record.FormKey.ID:X}";

    private IReadOnlyList<Change> Changes(LeveledItem record) =>
        [.. BuiltPatchers.Open("robco", _modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(_modlist.Context(record)).Select(e => e.Change)];
}
