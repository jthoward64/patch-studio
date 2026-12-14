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

public sealed class TraitGesturesTests
{
    private static readonly FormKey Heavy = FakeRecords.Keyword("ArmorHeavy");

    private static readonly PatcherSessions Sessions = PatcherSessions.Open(
        [new FakePatcher("vanilla", [new FakeTrait("heavy", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(Heavy)))])])],
        null!);

    private readonly Core.Records.RecordContext _cuirass = FakeRecords.Armor("Cuirass", "Iron Cuirass");
    private readonly Core.Records.RecordContext _robe = FakeRecords.Armor("Robe", "Mage Robe");

    [Fact]
    public void UntickingATraitOnSomeOfTheRecordsARuleNamesTakesThemOutOfIt()
    {
        var both = new Rule(new AnyOf([new FormIs(_cuirass.FormKey), new FormIs(_robe.FormKey)]), [new HasTrait("vanilla:heavy")]);

        var recorded = Record(new ApplyTrait("vanilla:heavy", [_cuirass.FormKey, _robe.FormKey]), new RemoveTrait("vanilla:heavy", [_robe.FormKey]));

        recorded.ShouldBe([new AddRule(both), new ReplaceRule(both, [new Rule(new FormIs(_cuirass.FormKey), [new HasTrait("vanilla:heavy")])])]);
        Replay(recorded).Traits.Keys.ShouldBe([_cuirass.FormKey]);
    }

    [Fact]
    public void UntickingATraitOnEveryRecordARuleNamesRemovesTheRule()
    {
        var recorded = Record(new ApplyTrait("vanilla:heavy", [_cuirass.FormKey]), new RemoveTrait("vanilla:heavy", [_cuirass.FormKey]));

        recorded.ShouldBe([Applied(_cuirass.FormKey), new RemoveRule(Applied(_cuirass.FormKey).Rule)]);
        Replay(recorded).Edits.ShouldBeEmpty();
    }

    [Fact]
    public void UntickingATraitAFilteredRuleAppliesTakesItOffAndTickingItAgainTakesThatBack()
    {
        var every = new AddRule(new Rule(new RecordTypeIs("Armor"), [new HasTrait("vanilla:heavy")]));
        var off = new Rule(new FormIs(_robe.FormKey), [new NotTrait("vanilla:heavy")]);

        var unticked = Record(every, new RemoveTrait("vanilla:heavy", [_robe.FormKey]));
        var ticked = Record([.. unticked, new ApplyTrait("vanilla:heavy", [_robe.FormKey])]);

        unticked.ShouldBe([every, new AddRule(off)]);
        Replay(unticked).Traits.Keys.ShouldBe([_cuirass.FormKey]);
        ticked.ShouldBe([every, new AddRule(off), new RemoveRule(off)]);
        Replay(ticked).Traits.Keys.ShouldBe([_cuirass.FormKey, _robe.FormKey], ignoreOrder: true);
    }

    [Fact]
    public void ApplyingATraitARecordAlreadyHasRecordsNothing() =>
        Record(Applied(_cuirass.FormKey), new ApplyTrait("vanilla:heavy", [_cuirass.FormKey])).ShouldBe([Applied(_cuirass.FormKey)]);

    [Fact]
    public void TakingATraitOutOfARuleKeepsTheRulesOtherChangesOnTheRecord()
    {
        var both = new Rule(new AnyOf([new FormIs(_cuirass.FormKey), new FormIs(_robe.FormKey)]), [new HasTrait("vanilla:heavy"), new SetName("Plate")]);

        var recorded = Record(new AddRule(both), new RemoveTrait("vanilla:heavy", [_robe.FormKey]));

        recorded.ShouldBe(
        [
            new AddRule(both),
            new ReplaceRule(both, [new Rule(new FormIs(_cuirass.FormKey), both.Changes), new Rule(new FormIs(_robe.FormKey), [new SetName("Plate")])]),
        ]);
        Replay(recorded).Edits.Select(e => e.Edit).ShouldBe(
            [new Edit(_cuirass.FormKey, new AddKeyword(new KeywordForm(Heavy))), new Edit(_cuirass.FormKey, new SetName("Plate")), new Edit(_robe.FormKey, new SetName("Plate"))],
            ignoreOrder: true);
    }

    [Fact]
    public void GesturesInOneStepEachSeeTheRulesTheOnesBeforeThemCameTo()
    {
        var plated = new AddRule(new Rule(new FormIs(_robe.FormKey), [new SetName("Plate")]));
        ProjectAction[] gestures =
        [
            new ApplyTrait("vanilla:heavy", [_cuirass.FormKey, _robe.FormKey]),
            new RemoveTrait("vanilla:heavy", [_robe.FormKey]),
            new ApplyTrait("vanilla:heavy", [_robe.FormKey]),
            new RemoveTrait("vanilla:heavy", [_cuirass.FormKey, _robe.FormKey]),
        ];

        var together = TraitGestures.Resolve(gestures, ProjectReplay.Rules([plated]), (resolved, only) => ProjectReplay.Replay([plated, .. resolved], Sessions, Find, null, OfType, only));

        together.ShouldBe(Record([plated, .. gestures]).Skip(1));
        Replay([plated, .. together]).Traits.ShouldBeEmpty();
    }

    private static AddRule Applied(FormKey record) => new(new Rule(new FormIs(record), [new HasTrait("vanilla:heavy")]));

    private IReadOnlyList<ProjectAction> Record(params ProjectAction[] actions) => GestureReplay.Record(actions, Sessions, Find, null, OfType);

    private ReplayResult Replay(IReadOnlyList<ProjectAction> actions) => ProjectReplay.Replay(actions, Sessions, Find, null, OfType);

    private IRecordContext? Find(FormKey key) => key == _cuirass.FormKey ? _cuirass : key == _robe.FormKey ? _robe : null;

    private IEnumerable<IRecordContext> OfType(string type) => type == "Armor" ? [_cuirass, _robe] : [];
}
