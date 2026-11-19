// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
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

    private static SetRecordFlag On(RecordFlagKind flag) => new(flag, true);

    private static SetRecordFlag Off(RecordFlagKind flag) => new(flag, false);

    private static string Pipe(LeveledItem record) => $"{record.FormKey.ModKey.FileName}|{record.FormKey.ID:X}";

    private IReadOnlyList<Change> Changes(LeveledItem record) =>
        [.. BuiltPatchers.Open("robco", _modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(_modlist.Context(record)).Select(e => e.Change)];
}
