// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

public sealed class RuleExportsTests
{
    private static readonly FormKey Heavy = FakeRecords.Keyword("ArmorHeavy");
    private static readonly FormKey Sturdy = FakeRecords.Keyword("Sturdy");

    private static readonly PatcherSessions Sessions = PatcherSessions.Open(
        [
            new FakePatcher("t", [
                new FakeTrait("sturdy", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(Sturdy)))]),
                new FakeTrait("named", r => [new Edit(r.FormKey, new SetName($"{r.Name} [S]"))]),
            ]),
        ],
        null!);

    private readonly Core.Records.RecordContext _cuirass = FakeRecords.Armor("Cuirass", "Iron Cuirass", Heavy);
    private readonly Core.Records.RecordContext _boots = FakeRecords.Armor("Boots", "Iron Boots", Heavy);
    private readonly Core.Records.RecordContext _robe = FakeRecords.Armor("Robe", "Mage Robe");

    private static Rule HeavyGets(Change change) => new(new AllOf([new RecordTypeIs("Armor"), new HasKeyword(new KeywordForm(Heavy))]), [change]);

    [Fact]
    public void ARuleAWriterCanWriteGoesToItAsARuleInPlaceOfItsEdits()
    {
        var rule = HeavyGets(new HasTrait("t:sturdy"));
        var writer = new RuleWriter("kid");

        var plan = Lift([new AddRule(rule)], writer);

        plan.Assignments.ShouldBeEmpty();
        plan.Rules.ShouldHaveSingleItem().Rule.ShouldBe(new WrittenRule(rule.Filter, "Armor", [new AddKeyword(new KeywordForm(Sturdy))]));
        plan.Rules.Single().Writer.ShouldBe(writer);
        plan.Notes.ShouldBeEmpty();
    }

    [Fact]
    public void ARuleTheWriterCannotWriteIsWrittenRecordByRecordAndSaysWhy()
    {
        var plan = Lift([new AddRule(HeavyGets(new HasTrait("t:sturdy")))], new RuleWriter("kid", rules: false));

        plan.Rules.ShouldBeEmpty();
        plan.Assignments.ShouldHaveSingleItem().Edits.Select(e => e.Edit.Target).ShouldBe([_cuirass.FormKey, _boots.FormKey], ignoreOrder: true);
        plan.Notes.ShouldHaveSingleItem().ShouldBeOfType<RuleRecordByRecord>().Reason.ShouldBe(RuleSplitReason.WriterCannotWrite);
    }

    [Fact]
    public void ARuleDoingSomethingDifferentToEachRecordIsWrittenRecordByRecord()
    {
        var plan = Lift([new AddRule(HeavyGets(new HasTrait("t:named")))], new RuleWriter("kid"));

        plan.Rules.ShouldBeEmpty();
        plan.Notes.ShouldHaveSingleItem().ShouldBeOfType<RuleRecordByRecord>().Reason.ShouldBe(RuleSplitReason.DiffersByRecord);
    }

    [Fact]
    public void AFilterTestingWhatAnotherFrameworkChangesIsWrittenRecordByRecordButWhatAPluginChangesIsFine()
    {
        var robeHeavy = new AddRule(new Edit(_robe.FormKey, new AddKeyword(new KeywordForm(Heavy))));
        var sturdy = new AddRule(HeavyGets(new HasTrait("t:sturdy")));
        var kid = new RuleWriter("kid");

        var framework = Lift([robeHeavy, sturdy], kid);
        var plugin = Lift([robeHeavy, sturdy], new RuleWriter(EspWriter.Id, rules: false, edit: e => e == robeHeavy.Rule.Changes.Select(c => new Edit(_robe.FormKey, c)).Single()), kid);

        framework.Rules.ShouldBeEmpty();
        framework.Notes.ShouldBe([new RuleRecordByRecord(3, kid.Info, RuleSplitReason.FindsDifferently, 2)]);
        plugin.Rules.ShouldHaveSingleItem().Writer.ShouldBe(kid);
        plugin.Notes.ShouldBeEmpty();
    }

    [Fact]
    public void ARuleTheFrameworkWouldReadMoreBroadlyIsWrittenRecordByRecord()
    {
        var plan = Lift([new AddRule(HeavyGets(new HasTrait("t:sturdy")))], new RuleWriter("kid", reads: _ => new RecordTypeIs("Armor")));

        plan.Rules.ShouldBeEmpty();
        plan.Notes.ShouldHaveSingleItem().ShouldBeOfType<RuleRecordByRecord>().ShouldSatisfyAllConditions(
            n => n.Writer.Id.ShouldBe("kid"), n => n.Reason.ShouldBe(RuleSplitReason.FindsDifferently), n => (n.Records, n.FoundInGame).ShouldBe((2, 3)));
    }

    [Fact]
    public void ARuleTheFrameworkReadsMoreBroadlyButFindingTheSameRecordsTodayIsWrittenAsARuleWithANote()
    {
        var sturdy = new HasKeyword(new KeywordForm(Sturdy));
        var kid = new RuleWriter("kid", reads: r => new AnyOf([r.Filter, new AllOf([new RecordTypeIs("Armor"), sturdy])]));

        var plan = Lift([new AddRule(HeavyGets(new HasTrait("t:sturdy")))], kid);

        plan.Rules.ShouldHaveSingleItem();
        plan.Notes.ShouldBe([new RuleReadsDifferently(2, kid.Info, [sturdy], [])]);
    }

    [Fact]
    public void ARuleTheFrameworkReadsToMeanTheSameHasNoNote()
    {
        var plan = Lift(
            [new AddRule(HeavyGets(new HasTrait("t:sturdy")))],
            new RuleWriter("kid", reads: r => new AnyOf([new AllOf([new RecordTypeIs("Armor"), new HasKeyword(new KeywordForm(Heavy))])])));

        plan.Rules.ShouldHaveSingleItem();
        plan.Notes.ShouldBeEmpty();
    }

    [Fact]
    public void ARuleWrittenToAPluginSaysItCoversOnlyTheRecordsItMatchesNow()
    {
        var plan = Lift([new AddRule(HeavyGets(new HasTrait("t:sturdy")))], new RuleWriter(EspWriter.Id));

        plan.Rules.ShouldBeEmpty();
        plan.Assignments.ShouldHaveSingleItem().Edits.Count.ShouldBe(2);
        plan.Notes.ShouldHaveSingleItem().ShouldBeOfType<RuleAsMatchedNow>();
    }

    [Fact]
    public void TheExporterHandsAWriterItsRulesUnderItsName()
    {
        var requests = new List<WriteRequest>();
        var writer = new RuleWriter("kid", write: r =>
        {
            requests.Add(r);
            return new WriteResult(["kid.ini"], []);
        });
        var plan = Lift([new AddRule(HeavyGets(new HasTrait("t:sturdy")))], writer);

        var result = Exporter.Export(plan, Records(), null!, new MemoryFiles(), _ => "Mine");

        result.Files.ShouldBe(["kid.ini"]);
        var request = requests.ShouldHaveSingleItem();
        request.Edits.ShouldBeEmpty();
        request.Rules.ShouldNotBeNull().ShouldBe(plan.Rules.Select(r => r.Rule));
        request.Name.ShouldBe("Mine");
    }

    private ExportPlan Lift(IReadOnlyList<ProjectAction> actions, params IWriter[] writers)
    {
        var replay = ProjectReplay.Replay(actions, Sessions, k => Records().GetValueOrDefault(k), null, OfType);
        // each Edit goes to the first writer that expresses it, as if its layer had that writer's target
        IWriter? First(AppliedEdit edit) => writers.FirstOrDefault(w => w.CanExpress(edit.Edit, Records()[edit.Edit.Target]));
        var targets = writers.Select(w => ((IWriter?)w, (IReadOnlyList<AppliedEdit>)[.. replay.Edits.Where(e => First(e) == w)]));
        return RuleExports.Lift(ExportPlan.For(targets, Records()), replay.Matched, OfType, null!);
    }

    private Dictionary<FormKey, IRecordContext> Records() =>
        new() { [_cuirass.FormKey] = _cuirass, [_boots.FormKey] = _boots, [_robe.FormKey] = _robe };

    private IEnumerable<IRecordContext> OfType(string type) => type == "Armor" ? [_cuirass, _boots, _robe] : [];

    private sealed class RuleWriter(
        string id, bool rules = true, Func<Edit, bool>? edit = null, Func<WriteRequest, WriteResult>? write = null, Func<WrittenRule, RuleFilter>? reads = null) : IWriter
    {
        public WriterInfo Info { get; } = new(id, id);

        public bool CanExpress(Edit e, IRecordContext target) => edit?.Invoke(e) ?? true;

        public RuleFilter? AsRead(WrittenRule rule) => rules ? reads?.Invoke(rule) ?? rule.Filter : null;

        public WriteResult Write(WriteRequest request) => write?.Invoke(request) ?? new WriteResult([], []);
    }
}
