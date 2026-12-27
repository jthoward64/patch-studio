// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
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
        var replay = GestureReplay.Replay([new ApplyTrait("p:everywhere", [a.FormKey])], sessions, r => r == a.FormKey ? a : b);

        var state = TraitStates.For(sessions, replay, [a, b], null!, _ => [], TestContext.Current.CancellationToken).ShouldHaveSingleItem();

        state.Trait.QualifiedName.ShouldBe("p:everywhere");
        state.Records.ShouldBe([a.FormKey, b.FormKey]);
        state.Applied.ShouldBe(1);
        state.Present.ShouldBe(1);
    }

    [Fact]
    public void TraitStatesShareOneListOfTheRecordsEachReadingItsOwnThroughIt()
    {
        var keyword = FakeRecords.Keyword("StatesShared");
        var a = FakeRecords.Armor("SharedA", "A");
        var b = FakeRecords.Armor("SharedB", "B");
        var sessions = PatcherSessions.Open([new FakePatcher("p", [new FakeTrait("one", _ => []), new FakeTrait("two", _ => []), new GatedFake("gated", keyword, b.FormKey)])], null!);
        var replay = GestureReplay.Replay([], sessions, r => r == a.FormKey ? a : b);

        var states = TraitStates.For(sessions, replay, [a, b], null!, _ => [], TestContext.Current.CancellationToken).ToDictionary(s => s.Trait.QualifiedName);

        states["p:one"].Records.ShouldBe([a.FormKey, b.FormKey]);
        states["p:two"].Records.ShouldBeSameAs(states["p:one"].Records);
        states["p:one"].Records.ShouldBeOfType<FormKey[]>();
        states["p:gated"].Records.ShouldBeOfType<RecordSubset>().ShouldBe([b.FormKey]);
    }

    [Fact]
    public void KnowsWhatThePluginGaveThatTheProjectsEditsTookAway()
    {
        var pistol = FakeRecords.Keyword("StatesPistol");
        var rifle = FakeRecords.Keyword("StatesRifle");
        var gun = FakeRecords.Armor("StatesGun", "Gun", pistol);
        var sessions = PatcherSessions.Open([new FakePatcher("p", [new KeywordFake("pistol", pistol, rifle), new KeywordFake("rifle", rifle, pistol)])], null!);
        var replay = GestureReplay.Replay([new ApplyTrait("p:rifle", [gun.FormKey])], sessions, _ => gun);

        var states = TraitStates.For(sessions, replay, [gun], null!, _ => [], TestContext.Current.CancellationToken).ToDictionary(s => s.Trait.QualifiedName);

        (states["p:pistol"].OriginalOn.Count, states["p:pistol"].Present, states["p:pistol"].Replaced).ShouldBe((1, 0, true));
        (states["p:rifle"].OriginalOn.Count, states["p:rifle"].Present, states["p:rifle"].Replaced).ShouldBe((0, 1, false));
    }

    [Fact]
    public void ARecordAlreadyHavingATraitItsGateLeavesOutStillShowsItSoItCanBeTakenOff()
    {
        var erotic = FakeRecords.Keyword("StatesErotic");
        var body = FakeRecords.Armor("StatesBody", "Body");
        var bra = FakeRecords.Armor("StatesBra", "Bra", erotic);
        var gloves = FakeRecords.Armor("StatesGloves", "Gloves");
        var sessions = PatcherSessions.Open([new FakePatcher("p", [new GatedFake("erotic", erotic, body.FormKey)])], null!);
        var replay = GestureReplay.Replay([], sessions, r => r == body.FormKey ? body : r == bra.FormKey ? bra : gloves);

        var state = TraitStates.For(sessions, replay, [body, bra, gloves], null!, _ => [], TestContext.Current.CancellationToken).ShouldHaveSingleItem();

        state.Records.ShouldBe([body.FormKey, bra.FormKey]);
        state.PresentOn.ShouldBe([bra.FormKey]);
    }

    [Theory]
    [InlineData(2, 0, 1, false, "apply")]
    [InlineData(2, 0, 1, true, "apply")]
    [InlineData(2, 1, 1, false, "apply")]
    [InlineData(2, 1, 2, false, "remove")]
    [InlineData(2, 0, 2, true, "remove")]
    [InlineData(2, 0, 2, false, null)]
    public void TogglingAppliesUnlessEveryRecordHasItAndRemovesOnlyWhatTheProjectCanTakeOff(int records, int applied, int present, bool carried, string? expected)
    {
        var trait = new SessionTrait("p:t", new FakePatcher("p", []).Manifest, new FakeTrait("t", _ => []));
        var keys = Enumerable.Range(1, records).Select(i => FakeRecords.Armor($"Toggle{i}", "T").FormKey).ToList();

        var action = new TraitState(trait, keys, keys.Take(applied).ToHashSet(), keys.Take(present).ToHashSet(), new HashSet<FormKey>(), Carried: carried).Toggle();

        (action switch { ApplyTrait => "apply", RemoveTrait => "remove", _ => null }).ShouldBe(expected);
    }

    [Fact]
    public void ATraitCanBeTakenOffWhereAPluginsKeywordGivesItButNotWhereAFrameworkOrALinkDoes()
    {
        var keyword = FakeRecords.Keyword("StatesCarried");
        var worn = FakeRecords.Armor("StatesWorn", "Worn", keyword);
        var bare = FakeRecords.Armor("StatesBare", "Bare");
        var add = new Edit(bare.FormKey, new AddKeyword(new KeywordForm(keyword)));
        var linked = new FakeTrait("linked", _ => [], present: _ => true);
        var sessions = PatcherSessions.Open([new FakePatcher("p", [new KeywordFake("worn", keyword, FakeRecords.Keyword("StatesOther")), linked])], null!);
        TraitState Of(string trait, IRecordContext record, params AppliedEdit[] baseline) =>
            TraitStates.For(sessions, GestureReplay.Replay([], sessions, _ => record), [record], null!, _ => baseline, TestContext.Current.CancellationToken).Single(s => s.Trait.QualifiedName == trait);

        Of("p:worn", worn).Toggle().ShouldBeOfType<RemoveTrait>().Records.ShouldBe([worn.FormKey]);
        // a framework gives it back after the project's Edits
        var framework = new AppliedEdit(add, new RuntimeOrigin("KID", new RuleSource("A_KID.ini", 1), null));
        Of("p:worn", bare, framework).ShouldSatisfyAllConditions(s => s.PresentOnAll.ShouldBeTrue(), s => s.Toggle().ShouldBeNull());
        Of("p:linked", worn).Toggle().ShouldBeNull();
    }

    [Theory]
    [InlineData(null, TraitFit.Usual)]
    [InlineData("Armor", TraitFit.Usual)]
    [InlineData("Armor,Weapon", TraitFit.Mixed)]
    [InlineData("Weapon", TraitFit.Unusual)]
    [InlineData("", TraitFit.Unused)]
    public void FitsArmorBestWhenOnlyArmorUsesItThenWhenOthersDoTooThenWhenOnlyOthersDoThenWhenNothingDoes(string? usedOn, TraitFit expected)
    {
        var trait = new SessionTrait("p:t", new FakePatcher("p", []).Manifest, new FakeTrait("t", _ => []));
        var used = usedOn?.Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

        var state = new TraitState(trait, [], new HashSet<FormKey>(), new HashSet<FormKey>(), new HashSet<FormKey>(), used, new HashSet<string> { "Armor" });

        state.Fit.ShouldBe(expected);
    }

    private sealed class KeywordFake(string name, FormKey keyword, FormKey other) : ITrait
    {
        public TraitInfo Info { get; } = new(name, name, ExclusiveGroup: "type");

        public bool AppliesTo(IRecordContext record) => true;

        public bool IsPresent(IRecordContext record) => record.Keywords.Contains(keyword);

        public IEnumerable<Edit> Expand(IRecordContext record) => [new Edit(record.FormKey, new RemoveKeyword(new KeywordForm(other))), new Edit(record.FormKey, new AddKeyword(new KeywordForm(keyword)))];
    }

    // applies to one record only, as a keyword gated to the body slot does
    private sealed class GatedFake(string name, FormKey keyword, FormKey only) : ITrait
    {
        public TraitInfo Info { get; } = new(name, name);

        public bool AppliesTo(IRecordContext record) => record.FormKey == only;

        public bool IsPresent(IRecordContext record) => record.Keywords.Contains(keyword);

        public IEnumerable<Edit> Expand(IRecordContext record) => [new Edit(record.FormKey, new AddKeyword(new KeywordForm(keyword)))];
    }

    private sealed class ThrowingTrait : ITrait
    {
        public TraitInfo Info { get; } = new("throws", "Throws");

        public bool AppliesTo(IRecordContext record) => throw new InvalidOperationException();

        public IEnumerable<Contract.Edits.Edit> Expand(IRecordContext record) => [];
    }
}
