// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.SkyPatcher;

public sealed class SkyPatcherNpcLevelTests
{
    private const string Root = "SKSE/Plugins/SkyPatcher";
    private const string Settings = "[Patcher]\niEnableNPCPatching=1\n";

    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly Npc _guard;
    private readonly Npc _follower;
    private readonly Npc _player;

    public SkyPatcherNpcLevelTests()
    {
        _player = new Npc(FormKey.Factory("000007:Skyrim.esm"), SkyrimRelease.SkyrimSE) { EditorID = "Player" };
        _master.Npcs.Add(_player);
        _guard = _master.Npcs.AddNew("Guard");
        _guard.Configuration.Level = new NpcLevel { Level = 10 };
        _guard.Configuration.Flags = NpcConfiguration.Flag.AutoCalcStats;
        _follower = _master.Npcs.AddNew("Follower");
        _follower.Configuration.Level = new PcLevelMult { LevelMult = 1 };
        _follower.Configuration.Flags = NpcConfiguration.Flag.AutoCalcStats;
    }

    [Fact]
    public void FlagsSkipThePlayerAndTheLevelIsTheOneNumberTheGameKeepsForAFixedLevelOrThousandthsOfThePlayers()
    {
        var (modlist, layer) = Layer(
            $"filterByNpcs={All}:setAutoCalcStats=False:setEssential=yes:setProtected=maybe:level=1500.9:calcLevelMin=2:calcLevelMax=70000:levelRange=1~40:staminaBonus=50");

        Of(modlist, layer, _guard).ShouldBe(
        [
            new SetRecordFlag(RecordFlagKind.AutoCalcStats, false), new SetRecordFlag(RecordFlagKind.Essential, true),
            new SetField(RecordField.Level, 1500), new SetField(RecordField.CalcLevelMin, 2),
        ], ignoreOrder: true);
        Of(modlist, layer, _follower).ShouldBe(
        [
            new SetRecordFlag(RecordFlagKind.AutoCalcStats, false), new SetRecordFlag(RecordFlagKind.Essential, true),
            new SetField(RecordField.LevelMult, 1.5f), new SetField(RecordField.CalcLevelMin, 2),
        ], ignoreOrder: true);
        Of(modlist, layer, _player).ShouldBe([new SetField(RecordField.Level, 1500), new SetField(RecordField.CalcLevelMin, 2)], ignoreOrder: true);
        layer.Problems.Select(p => p.Text).ShouldHaveSingleItem().ShouldContain("(calcLevelMax)");
    }

    [Fact]
    public void ALevelAfterFollowingThePlayerIsSwitchedOnIsThousandthsOfThePlayers()
    {
        var (modlist, layer) = Layer($"filterByNpcs={Pipe(_guard)}:setPcLevelMult=Yes:level=2000");

        Of(modlist, layer, _guard).ShouldBe([new SetField(RecordField.LevelMult, 2)]);
        layer.Problems.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("1", true)]
    [InlineData("0", false)]
    public void SwitchedOffWithALevelAnNpcFollowingThePlayerTakesItOnlyWhenTheIniSetsItDirectly(string directly, bool decided)
    {
        var (modlist, layer) = Layer(
            $"filterByNpcs={All}:setPcLevelMult=false=40~50,true=3",
            $"[Features]\niEnableSetLevelDirectlyByPCMult={directly}\n");

        Of(modlist, layer, _follower).ShouldBe(decided ? [new SetField(RecordField.Level, 40)] : []);
        Of(modlist, layer, _guard).ShouldBeEmpty();
        Of(modlist, layer, _player).ShouldBeEmpty();
        if (decided)
        {
            layer.Problems.ShouldBeEmpty();
        }
        else
        {
            layer.Problems.Select(p => p.Text).ShouldHaveSingleItem().ShouldContain("(setPcLevelMult)");
        }
    }

    [Theory]
    [InlineData("no", false)]
    [InlineData(" TRUE ", true)]
    public void ALoneWordSwitchesFollowingThePlayerReadingTheOneNumberAsTheOtherWithoutALevel(string word, bool on)
    {
        var (modlist, layer) = Layer($"filterByNpcs={All}:setPcLevelMult={word}");

        Of(modlist, layer, on ? _guard : _follower).ShouldBe([on ? new SetField(RecordField.LevelMult, 0.01f) : new SetField(RecordField.Level, 1000)]);
        Of(modlist, layer, _player).ShouldBeEmpty();
    }

    [Fact]
    public void ALevelRangeAndBonusesCountOnlyWithChangeStatsWhichStaysAsWritten()
    {
        var (_, layer) = Layer($"filterByNpcs={Pipe(_guard)}:changeStats=health=600,calcStamina=10:levelRange=1~40:staminaBonus=50:level=abc");

        layer.Problems.Select(p => p.Text).ShouldHaveSingleItem().ShouldContain("(changeStats, levelRange, staminaBonus)");
    }

    private string All => $"{Pipe(_guard)},{Pipe(_follower)},{Pipe(_player)}";

    private (TestModlist Modlist, IRuntimeLayer Layer) Layer(string line, string features = "")
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Files[$"{Root}.ini"] = Settings + features;
        modlist.Files[$"{Root}/npc/a.ini"] = line;
        return (modlist, BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem());
    }

    private static IEnumerable<Change> Of(TestModlist modlist, IRuntimeLayer layer, IMajorRecordGetter npc) =>
        layer.ExpandDeclared(modlist.Context(npc)).Select(e => e.Change).Where(c => c is not FrameworkAction);

    private static string Pipe(Npc record) => $"{record.FormKey.ModKey.FileName}|{record.FormKey.ID:X}";
}
