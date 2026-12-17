// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

/// <summary>Traits set to a number or a text, from the gesture to the Edits, the states and the suggestions.</summary>
public sealed class ValueTraitTests
{
    private static readonly PatcherSessions Sessions = PatcherSessions.Open(
        [new FakePatcher("p", [new FakeValueTrait("weight"), new FakeValueTrait("label", TraitValueKind.Text)])], null!);

    private readonly Core.Records.RecordContext _cuirass = FakeRecords.Armor("ValueCuirass", "Iron Cuirass");
    private readonly Core.Records.RecordContext _robe = FakeRecords.Armor("ValueRobe", "Mage Robe");

    [Fact]
    public void SettingANumberThenAnotherKeepsOnlyTheLastAndSettingItAgainRecordsNothing()
    {
        var once = Record(Weigh(4, _cuirass, _robe));
        var twice = Record([.. once, Weigh(7.5, _robe)]);

        Edits(once).ShouldBe([Weighs(_cuirass, 4), Weighs(_robe, 4)], ignoreOrder: true);
        Edits(twice).ShouldBe([Weighs(_cuirass, 4), Weighs(_robe, 7.5)], ignoreOrder: true);
        Record([.. twice, Weigh(7.5, _robe)]).ShouldBe(twice);
        ProjectReplay.Rules(twice).ShouldBe(
        [
            new Rule(new FormIs(_cuirass.FormKey), [new HasTrait("p:weight", Value: TraitValue.Of(4))]),
            new Rule(new FormIs(_robe.FormKey), [new HasTrait("p:weight", Value: TraitValue.Of(7.5))]),
        ]);
        Edits(Record([.. twice, new RemoveTrait("p:weight", [_cuirass.FormKey, _robe.FormKey])])).ShouldBeEmpty();
    }

    [Fact]
    public void AValueOverAFilteredRulesOverridesItForTheRecord()
    {
        var every = new AddRule(new Rule(new RecordTypeIs("Armor"), [new HasTrait("p:weight", Value: TraitValue.Of(4))]));

        Edits(Record(every, Weigh(9, _robe))).ShouldBe([Weighs(_cuirass, 4), Weighs(_robe, 9)], ignoreOrder: true);
    }

    [Fact]
    public void ATextTraitMakesItsEditAndOneWithoutAValueOrWithOneItRefusesMakesNone()
    {
        Edits(Record(new ApplyTrait("p:label", [_robe.FormKey], Value: TraitValue.Of("Old Robe")))).ShouldBe([new Edit(_robe.FormKey, new SetName("Old Robe"))]);
        Edits(Record(new ApplyTrait("p:weight", [_robe.FormKey]))).ShouldBeEmpty();
        Edits(Record(Weigh(-1, _robe))).ShouldBeEmpty();
        Edits(Record(new ApplyTrait("p:weight", [_robe.FormKey], Value: TraitValue.Of("heavy")))).ShouldBeEmpty();
    }

    [Fact]
    public void ItsStateHoldsTheValueTheRecordsShareAndSaysWhenTheyDiffer()
    {
        TraitState State(params ProjectAction[] actions) =>
            TraitStates.For(Sessions, Replay(Record(actions)), [_cuirass, _robe], null!, _ => [], TestContext.Current.CancellationToken).Single(s => s.Trait.QualifiedName == "p:weight");

        var (none, shared, some, different) = (State(), State(Weigh(4, _cuirass, _robe)), State(Weigh(4, _robe)), State(Weigh(4, _robe), Weigh(5, _cuirass)));

        new[] { none, shared, some, different }.Select(s => (s.Value, s.Differs)).ShouldBe([(null, false), (TraitValue.Of(4), false), (null, true), (null, true)]);
        shared.SameAs(State(Weigh(5, _cuirass, _robe))).ShouldBeFalse();
        (none.Toggle(), shared.Toggle()).ShouldBe((null, new RemoveTrait("p:weight", shared.Records)));
    }

    [Fact]
    public void ASuggestedValueShowsWhereTheRecordHoldsAnotherAndAcceptingItKeepsTheValue()
    {
        var heavy = FakeRecords.Armor("ValueHeavy", "Heavy");
        ((Mutagen.Bethesda.Skyrim.IArmor)heavy.Record).Weight = 9;
        var light = FakeRecords.Armor("ValueLight", "Light");
        ((Mutagen.Bethesda.Skyrim.IArmor)light.Record).Weight = 3;
        var sessions = PatcherSessions.Open([new FakePatcher("p", [new FakeValueTrait("weight")], [new Weigher()])], null!);
        var replay = GestureReplay.Replay([], sessions, r => r == heavy.FormKey ? heavy : light);

        var found = SuggestionStates.For(sessions, replay, [heavy, light], null!, new SuggestionAsk([.. sessions.Recipes], Running: true), null, TestContext.Current.CancellationToken);

        found.Select(s => (s.Records.Single(), s.Value)).ShouldBe([(heavy.FormKey, TraitValue.Of(3))]);
        var accepted = SuggestionStates.Accepting(found).ShouldHaveSingleItem();
        (accepted.Trait, accepted.Recipe, accepted.Value).ShouldBe(("p:weight", "p:weigher", TraitValue.Of(3)));
    }

    // every armor should weigh 3
    private sealed class Weigher : IRecipe
    {
        public RecipeInfo Info { get; } = new("weigher", "Weigher");

        public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string> { "Armor" };

        public IReadOnlySet<string> Traits { get; } = new HashSet<string> { "p:weight" };

        public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) => [new Suggestion("p:weight", "too heavy", Value: TraitValue.Of(3))];
    }

    private static ApplyTrait Weigh(double weight, params Core.Records.RecordContext[] records) => new("p:weight", [.. records.Select(r => r.FormKey)], Value: TraitValue.Of(weight));

    private static Edit Weighs(Core.Records.RecordContext record, double weight) => new(record.FormKey, new SetField(RecordField.Weight, weight));

    private IEnumerable<Edit> Edits(IReadOnlyList<ProjectAction> actions) => Replay(actions).Edits.Select(e => e.Edit);

    private IReadOnlyList<ProjectAction> Record(params ProjectAction[] actions) => GestureReplay.Record(actions, Sessions, Find, null, OfType);

    private ReplayResult Replay(IReadOnlyList<ProjectAction> actions) => ProjectReplay.Replay(actions, Sessions, Find, null, OfType);

    private IRecordContext? Find(FormKey key) => key == _cuirass.FormKey ? _cuirass : key == _robe.FormKey ? _robe : null;

    private IEnumerable<IRecordContext> OfType(string type) => type == "Armor" ? [_cuirass, _robe] : [];
}
