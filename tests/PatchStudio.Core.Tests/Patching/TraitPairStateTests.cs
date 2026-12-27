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
    private static readonly string[] Badged = ["S1", "P1", "P2"];

    // Coat can only go first
    private static readonly TraitPair Layout = new(
        new TraitSelect("Tag", ["Coat", .. Badged]), new TraitSelect("Second", [.. Badged.Select(b => b + "#2")]), [.. Badged.Select(b => new SlotOption(b, b + "#2"))]);

    private readonly FormKey _a = FakeRecords.Armor("PairA", "A").FormKey;
    private readonly FormKey _b = FakeRecords.Armor("PairB", "B").FormKey;

    [Fact]
    public void APickForTheSecondSlotLeavesOutRecordsWithNothingInTheFirst()
    {
        var pair = Pair(present: [("S1", _a)]);

        pair.HasFirst.ShouldBeTrue();
        pair.PickSecond("P2#2").Select(Describe).ShouldBe([("apply", "p:P2#2", "_a")]);
        Pair(present: []).HasFirst.ShouldBeFalse();
    }

    [Fact]
    public void ReplacingTheFirstSlotKeepsASecondThePluginGaveByApplyingIt()
    {
        var pair = Pair(present: [("S1", _a), ("P1#2", _a), ("Coat", _b)]);

        pair.PickFirst("Coat").Select(Describe).ShouldBe([("apply", "p:Coat", "_a"), ("apply", "p:P1#2", "_a")]);
    }

    [Fact]
    public void EmptyingTheFirstSlotMovesTheSecondUpAndRemovesOnlyWhatWasApplied()
    {
        var pair = Pair(present: [("S1", _a), ("P1#2", _a)], applied: [("P1#2", _a)]);

        pair.PickFirst(null).Select(Describe).ShouldBe([("remove", "p:P1#2", "_a"), ("apply", "p:P1", "_a")]);
    }

    [Fact]
    public void PickingForTheFirstSlotWhatTheSecondHoldsMovesItUp()
    {
        var pair = Pair(present: [], applied: [("S1", _a), ("P1#2", _a)]);

        pair.PickFirst("P1").Select(Describe).ShouldBe([("remove", "p:P1#2", "_a"), ("apply", "p:P1", "_a, _b")]);
    }

    [Fact]
    public void EmptyingTheSecondSlotLeavesTheFirst()
    {
        var pair = Pair(present: [], applied: [("S1", _a), ("P1#2", _a)]);

        pair.PickSecond(null).Select(Describe).ShouldBe([("remove", "p:P1#2", "_a")]);
    }

    [Fact]
    public void EmptyingASlotTakesOffWhatThePluginsKeywordGaveIt()
    {
        var pair = Pair(present: [("S1", _a), ("P1#2", _a), ("P2", _b)], carried: true);

        pair.PickSecond(null).Select(Describe).ShouldBe([("remove", "p:P1#2", "_a")]);
        pair.PickFirst(null).Select(Describe).ShouldBe([("remove", "p:P1#2", "_a"), ("remove", "p:P2", "_b"), ("apply", "p:P1", "_a")]);
    }

    [Fact]
    public void SwappingTurnsEachRecordsOwnPairAround()
    {
        var pair = Pair(present: [("P1", _a), ("S1#2", _a), ("P2", _b), ("P1#2", _b)]);

        pair.CanSwap.ShouldBeTrue();
        pair.Swap().Select(Describe).ShouldBe([("apply", "p:S1", "_a"), ("apply", "p:P1#2", "_a"), ("apply", "p:P1", "_b"), ("apply", "p:P2#2", "_b")]);
    }

    [Theory]
    [InlineData("S1", "")]
    [InlineData("Coat", "P1#2")]
    public void SwappingPlansNothingWhereARecordsSlotsCannotTradePlaces(string first, string second)
    {
        var pair = Pair(present: [("P1", _a), ("S1#2", _a), (first, _b), (second, _b)]);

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

    private TraitPairState Pair((string Trait, FormKey Record)[] present, (string Trait, FormKey Record)[]? applied = null, bool carried = false)
    {
        var records = new[] { _a, _b };
        var manifest = new FakePatcher("p", []).Manifest;
        var states = TraitLayouts.Traits(Layout).ToDictionary(
            name => name,
            name => new TraitState(
                new SessionTrait("p:" + name, manifest, new FakeTrait(name, _ => [])),
                records,
                (applied ?? []).Where(a => a.Trait == name).Select(a => a.Record).ToHashSet(),
                present.Concat(applied ?? []).Where(p => p.Trait == name).Select(p => p.Record).ToHashSet(),
                new HashSet<FormKey>(),
                Carried: carried && present.Any(p => p.Trait == name)));
        return new TraitPairState(Layout, states.GetValueOrDefault);
    }
}
