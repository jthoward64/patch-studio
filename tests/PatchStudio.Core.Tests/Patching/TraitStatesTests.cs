// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class TraitStatesTests
{
    [Fact]
    public void CountsWhereEachApplicableTraitIsApplied()
    {
        var a = FakeRecords.Armor("StatesA", "A");
        var b = FakeRecords.Armor("StatesB", "B");
        var everywhere = new FakeTrait("everywhere", _ => []);
        var throws = new ThrowingTrait();
        var sessions = PatcherSessions.Open([new FakePatcher("p", [everywhere, throws])], null!);
        var replay = ProjectReplay.Replay([new ApplyTrait("p:everywhere", [a.FormKey])], sessions, r => r == a.FormKey ? a : b);

        var state = TraitStates.For(sessions, replay, [a, b], null!, _ => []).ShouldHaveSingleItem();

        state.Trait.QualifiedName.ShouldBe("p:everywhere");
        state.Records.ShouldBe([a.FormKey, b.FormKey]);
        state.Applied.ShouldBe(1);
        state.AppliedToAll.ShouldBeFalse();
        state.Present.ShouldBe(1);
    }

    [Theory]
    [InlineData(2, 0, 1, "apply")]
    [InlineData(2, 1, 1, "apply")]
    [InlineData(2, 1, 2, "remove")]
    [InlineData(2, 0, 2, null)]
    public void TogglingAppliesUnlessEveryRecordHasItAndRemovesOnlyWhatTheProjectApplied(int records, int applied, int present, string? expected)
    {
        var trait = new SessionTrait("p:t", new FakePatcher("p", []).Manifest, new FakeTrait("t", _ => []));
        var keys = Enumerable.Range(1, records).Select(i => FakeRecords.Armor($"Toggle{i}", "T").FormKey).ToList();

        var action = new TraitState(trait, keys, keys.Take(applied).ToHashSet(), keys.Take(present).ToHashSet()).Toggle();

        (action switch { ApplyTrait => "apply", RemoveTrait => "remove", _ => null }).ShouldBe(expected);
    }

    private sealed class ThrowingTrait : ITrait
    {
        public TraitInfo Info { get; } = new("throws", "Throws");

        public bool AppliesTo(IRecordContext record) => throw new InvalidOperationException();

        public IEnumerable<Contract.Edits.Edit> Expand(IRecordContext record) => [];
    }
}
