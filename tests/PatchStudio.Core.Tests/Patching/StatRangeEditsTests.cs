// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class StatRangeEditsTests
{
    private static readonly Fallout4Mod Mod = new(ModKey.FromFileName("StatRanges.esp"), Fallout4Release.Fallout4);

    private static readonly TestModlist Fallout4 = new(GameRelease.Fallout4, Mod);

    private static readonly IWriter Ranges = new RangeWriter();

    private static readonly EspWriter Plugin = new(GameRelease.Fallout4, null!, Mutagen.Bethesda.Strings.Language.English);

    [Fact]
    public void TheLastRangeForAStatDecidesItAndLeavesTheOtherStats()
    {
        var npc = Npc("RangedRaider");
        var (low, high, armored) = (new StatRange(50, 80), new StatRange(90, 120, 0.7, 1.5), new StatRange(5, 25, Enabled: false));

        var effective = EffectiveContext.Of(npc, [Edit(npc, NpcStat.Health, low), Edit(npc, NpcStat.DamageResist, armored), Edit(npc, NpcStat.Health, high)], Fallout4);

        ((IRecordContext)npc).StatRanges.ShouldBeEmpty();
        effective.StatRanges.ShouldBe(new Dictionary<NpcStat, StatRange> { [NpcStat.Health] = high, [NpcStat.DamageResist] = armored }, ignoreOrder: true);
        ChangeParts.Of(new SetStatRange(NpcStat.Health, low)).ShouldBe(ChangeParts.Of(new SetStatRange(NpcStat.Health, high)));
        ChangeParts.Of(new SetStatRange(NpcStat.Health, low)).ShouldNotBe(ChangeParts.Of(new SetStatRange(NpcStat.DamageResist, low)));
    }

    [Fact]
    public void APluginCannotCarryARangeSoOnlyARuntimeWriterExpressesOne()
    {
        var npc = Npc("RangedUnwritten");
        var edit = Edit(npc, NpcStat.Scale, new StatRange(0.9, 1.1));

        Expressibility.Expressible(Plugin, edit, npc).ShouldBeFalse();
        Expressibility.Expressible(Ranges, edit, npc).ShouldBeTrue();
    }

    [Fact]
    public void SettingARangeByHandReplacesOnlyThatStatsManualRangeAndShowsWhatTheSelectionHolds()
    {
        var (first, second) = (Npc("RangedFirst"), Npc("RangedSecond"));
        var (old, kept, wider) = (new StatRange(50, 80), new StatRange(1, 2), new StatRange(40, 100, 0.25));
        var hand = new HandEdits(ProjectReplay.Replay(
            [new AddRule(Edit(first, NpcStat.Health, old)), new AddRule(Edit(first, NpcStat.Scale, kept))], PatcherSessions.Open([], null!), k => k == first.FormKey ? first : second));

        var state = ManualEdits.State([first, second], hand, Fallout4, [Ranges]);
        var set = ManualEdits.SetStatRange([first], hand, NpcStat.Health, wider, [Ranges]);
        var cleared = ManualEdits.SetStatRange([first], hand, NpcStat.Health, null, [Ranges]);

        state.StatRanged.ShouldBeTrue();
        state.StatRanges[NpcStat.Health].ShouldBe([old, null], ignoreOrder: true);
        state.StatRanges[NpcStat.Scale].ShouldBe([kept, null], ignoreOrder: true);
        state.StatRanges[NpcStat.RadResist].ShouldBe([null]);
        set.Actions.ShouldBe([new RemoveRule(Edit(first, NpcStat.Health, old)), new AddRule(Edit(first, NpcStat.Health, wider))]);
        cleared.Actions.ShouldBe([new RemoveRule(Edit(first, NpcStat.Health, old))]);
        ManualEdits.State([first], hand, Fallout4, [Plugin]).StatRanged.ShouldBeFalse();
        ManualEdits.SetStatRange([second], hand, NpcStat.Health, wider, [Plugin]).Skipped.ShouldBe([second.FormKey]);
    }

    private static RecordContext Npc(string editorId) => new(Mod.Npcs.AddNew(editorId), "Npc", Mod.ModKey, _ => null);

    private static Edit Edit(RecordContext npc, NpcStat stat, StatRange range) => new(npc.FormKey, new SetStatRange(stat, range));

    private sealed class RangeWriter : IWriter
    {
        public WriterInfo Info { get; } = new("ranges", "Ranges");

        public bool CanExpress(Edit edit, IRecordContext target) => edit.Change is SetStatRange;

        public WriteResult Write(WriteRequest request) => new([], []);
    }
}
