// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Layout;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class TraitPairStateTests
{
    private static readonly SlotOption S1 = new("S1", "S1#2");
    private static readonly SlotOption S2 = new("S2", "S2#2");
    private static readonly SlotOption P1 = new("P1", "P1#2");
    private static readonly SlotOption P2 = new("P2", "P2#2");

    private readonly FormKey _a = FakeRecords.Armor("PairA", "A").FormKey;
    private readonly FormKey _b = FakeRecords.Armor("PairB", "B").FormKey;

    [Fact]
    public void EachListShowsTheTagEveryRecordHoldsFromItInEitherSlot()
    {
        var pair = Pair(present: [("S1", _a), ("P1#2", _a), ("S2", _b), ("P1#2", _b)]);

        pair.Value(false, out var setsMixed).ShouldBeNull();
        setsMixed.ShouldBeTrue();
        pair.Value(true, out var partsMixed).ShouldBe(P1);
        partsMixed.ShouldBeFalse();
        (pair.Swapped, pair.CanSwap).ShouldBe((false, true));
    }

    [Fact]
    public void APickFillsTheSecondSlotWhereTheOtherListHoldsTheFirstAndLeavesTheOtherListAlone()
    {
        var pair = Pair(present: [("S1", _a), ("P1#2", _a), ("S2", _b)]);

        pair.Pick(true, P2).Select(Describe).ShouldBe([("apply", "p:P2#2", "_a, _b")]);
    }

    [Fact]
    public void ReplacingTheFirstSlotKeepsASecondThePluginGaveByApplyingIt()
    {
        var pair = Pair(present: [("S1", _a), ("P1#2", _a), ("S2", _b)]);

        pair.Pick(false, S2).Select(Describe).ShouldBe([("apply", "p:S2", "_a"), ("apply", "p:P1#2", "_a")]);
    }

    [Fact]
    public void TakingAListsTagOffMovesTheOtherListsUpAndRemovesOnlyWhatWasApplied()
    {
        var pair = Pair(present: [("S1", _a), ("P1#2", _a)], applied: [("P1#2", _a)]);

        pair.Pick(false, null).Select(Describe).ShouldBe([("remove", "p:P1#2", "_a"), ("apply", "p:P1", "_a")]);
    }

    [Fact]
    public void SwappingTurnsEachRecordsOwnPairAround()
    {
        var pair = Pair(present: [("P1", _a), ("S1#2", _a), ("P2", _b), ("S2#2", _b)]);

        pair.Swapped.ShouldBeTrue();
        pair.Swap().Select(Describe).ShouldBe([("apply", "p:S1", "_a"), ("apply", "p:P1#2", "_a"), ("apply", "p:S2", "_b"), ("apply", "p:P2#2", "_b")]);
    }

    [Fact]
    public void SwappingPlansNothingWhereARecordHoldsATagInOneSlotOnly()
    {
        var pair = Pair(present: [("P1", _a), ("S1#2", _a), ("S2", _b)]);

        pair.CanSwap.ShouldBeFalse();
        pair.Swap().ShouldBeEmpty();
    }

    private (string Kind, string Trait, string Records) Describe(ProjectAction action) => action switch
    {
        ApplyTrait apply => ("apply", apply.Trait, Names(apply.Records)),
        RemoveTrait remove => ("remove", remove.Trait, Names(remove.Records)),
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };

    private string Names(IEnumerable<FormKey> records) => string.Join(", ", records.Select(r => r == _a ? "_a" : r == _b ? "_b" : r.ToString()));

    private TraitPairState Pair((string Trait, FormKey Record)[] present, (string Trait, FormKey Record)[]? applied = null)
    {
        var records = new[] { _a, _b };
        var manifest = new FakePatcher("p", []).Manifest;
        var states = new[] { S1, S2, P1, P2 }.SelectMany(o => new[] { o.FirstSlot, o.SecondSlot }).ToDictionary(
            name => name,
            name => new TraitState(
                new SessionTrait("p:" + name, manifest, new FakeTrait(name, _ => [])),
                records,
                (applied ?? []).Where(a => a.Trait == name).Select(a => a.Record).ToHashSet(),
                present.Concat(applied ?? []).Where(p => p.Trait == name).Select(p => p.Record).ToHashSet(),
                new HashSet<FormKey>()));
        return new TraitPairState([S1, S2], [P1, P2], states.GetValueOrDefault, null);
    }
}
