// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.RobCo;

public sealed class RobCoNpcLevelTests
{
    private const string Root = "F4SE/Plugins/RobCo_Patcher";

    private readonly Fallout4Mod _master = new(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
    private readonly Npc _guard;
    private readonly Npc _follower;
    private readonly Npc _player;

    public RobCoNpcLevelTests()
    {
        _player = new Npc(FormKey.Factory("000007:Fallout4.esm"), Fallout4Release.Fallout4) { EditorID = "Player" };
        _master.Npcs.Add(_player);
        _guard = _master.Npcs.AddNew("Guard");
        _guard.Level = new NpcLevel { Level = 10 };
        _guard.Flags = Npc.Flag.Protected;
        _follower = _master.Npcs.AddNew("Follower");
        _follower.Level = new PcLevelMult { LevelMult = 1 };
        _follower.Flags = Npc.Flag.Protected;
    }

    [Fact]
    public void FlagsTakeOnlyTheWordsAsWrittenAndTheLevelIsTheOneNumberTheGameKeepsForAFixedLevelOrThousandthsOfThePlayers()
    {
        var (modlist, layer) = Layer(
            $"filterByNpcs={All}:setAutoCalcStats=true:setEssential=Yes:setProtected=false:level=1500.9:xpValueOffset=-5.7:calcLevelMin=3.9:calcLevelMax=40000:levelRange=1~40");

        Of(modlist, layer, _guard).ShouldBe(
        [
            new SetRecordFlag(RecordFlagKind.AutoCalcStats, true), new SetRecordFlag(RecordFlagKind.Protected, false), new SetField(RecordField.Level, 1500),
            new SetField(RecordField.XpValueOffset, -5), new SetField(RecordField.CalcLevelMin, 3),
        ], ignoreOrder: true);
        Of(modlist, layer, _follower).ShouldBe(
        [
            new SetRecordFlag(RecordFlagKind.AutoCalcStats, true), new SetRecordFlag(RecordFlagKind.Protected, false), new SetField(RecordField.LevelMult, 1.5f),
            new SetField(RecordField.XpValueOffset, -5), new SetField(RecordField.CalcLevelMin, 3),
        ], ignoreOrder: true);
        Of(modlist, layer, _player).ShouldContain(new SetRecordFlag(RecordFlagKind.AutoCalcStats, true));
        layer.Problems.Select(p => p.Text).ShouldHaveSingleItem().ShouldContain("(calcLevelMax)");
    }

    [Fact]
    public void SwitchedOffAnNpcFollowingThePlayerTakesTheLevelGivenAndSwitchedOnTheOneNumberIsReadAsThousandthsButNeverThePlayers()
    {
        var (modlist, layer) = Layer(
            $"filterByNpcs={All}:setPcLevelMult=false=40~50,true=3",
            $"filterByNpcs={Pipe(_guard)},{Pipe(_player)}:setPcLevelMult=YES=1");

        Of(modlist, layer, _follower).ShouldBe([new SetField(RecordField.Level, 40)]);
        Of(modlist, layer, _guard).ShouldBe([new SetField(RecordField.LevelMult, 0.01f)]);
        Of(modlist, layer, _player).ShouldBeEmpty();
        layer.Problems.ShouldBeEmpty();
    }

    private string All => $"{Pipe(_guard)},{Pipe(_follower)},{Pipe(_player)}";

    private (TestModlist Modlist, IRuntimeLayer Layer) Layer(params string[] lines)
    {
        var modlist = new TestModlist(GameRelease.Fallout4, _master);
        modlist.Files[$"{Root}.ini"] = "[Patcher]\niEnableNPCPatching=1\n";
        modlist.Files[$"{Root}/npc/a.ini"] = string.Join('\n', lines);
        return (modlist, BuiltPatchers.Open("robco", modlist).RuntimeLayers.ShouldHaveSingleItem());
    }

    private static IEnumerable<Change> Of(TestModlist modlist, IRuntimeLayer layer, Npc npc) =>
        layer.ExpandDeclared(modlist.Context(npc)).Select(e => e.Change).Where(c => c is not FrameworkAction);

    private static string Pipe(Npc record) => $"{record.FormKey.ModKey.FileName}|{record.FormKey.ID:X}";
}
