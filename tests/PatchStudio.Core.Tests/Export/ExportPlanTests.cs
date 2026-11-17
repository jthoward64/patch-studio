// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Tests.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

public sealed class ExportPlanTests
{
    [Fact]
    public void AssignsEachEditToTheFirstWriterThatCanExpressIt()
    {
        var armor = FakeRecords.Armor("A", "A");
        var records = new Dictionary<FormKey, IRecordContext> { [armor.FormKey] = armor };
        var keyword = new AppliedEdit(new AddKeyword(armor.FormKey, new RuntimeKeyword("K")), new ManualOrigin());
        var name = new AppliedEdit(new SetName(armor.FormKey, "B"), new ManualOrigin());
        var missing = new AppliedEdit(new SetName(FormKey.Factory("000001:Gone.esp"), "C"), new ManualOrigin());
        var keywords = new FakeWriter("kid", e => e is AddKeyword);
        var anything = new FakeWriter("esp", _ => true);
        var broken = new FakeWriter("broken", _ => throw new InvalidOperationException("bad"));

        var plan = ExportPlan.Make([keyword, name, missing], [broken, keywords, anything], records);

        plan.Assignments.Select(a => (a.Writer.Info.Id, a.Edits.Count)).ShouldBe([("kid", 1), ("esp", 1)]);
        plan.Assignments[0].Edits.ShouldBe([keyword]);
        plan.Unexpressed.ShouldBe([missing]);
    }

    [Fact]
    public void KeepsARecordsNameEditsOnOneWriter()
    {
        var armor = FakeRecords.Armor("PlanName", "A");
        var records = new Dictionary<FormKey, IRecordContext> { [armor.FormKey] = armor };
        var tag = new AppliedEdit(new AddNameTag(armor.FormKey, NameTagPosition.Suffix, "[X]"), new ManualOrigin());
        var keyword = new AppliedEdit(new AddKeyword(armor.FormKey, new RuntimeKeyword("K")), new ManualOrigin());
        var name = new AppliedEdit(new SetName(armor.FormKey, "A:B"), new ManualOrigin());
        var tagsOnly = new FakeWriter("skypatcher", e => e is AddNameTag or AddKeyword);
        var anything = new FakeWriter("esp", _ => true);

        var plan = ExportPlan.Make([tag, keyword, name], [tagsOnly, anything], records);

        plan.Assignments.Select(a => a.Writer.Info.Id).ShouldBe(["skypatcher", "esp"]);
        plan.Assignments[0].Edits.ShouldBe([keyword]);
        plan.Assignments[1].Edits.ShouldBe([tag, name]);
        plan.Unexpressed.ShouldBeEmpty();
    }

    [Fact]
    public void ReportsAWriterThatThrowsAndRunsTheRest()
    {
        var armor = FakeRecords.Armor("A", "A");
        var records = new Dictionary<FormKey, IRecordContext> { [armor.FormKey] = armor };
        var edit = new AppliedEdit(new SetName(armor.FormKey, "B"), new ManualOrigin());
        var throwing = new FakeWriter("x", _ => true, _ => throw new InvalidOperationException("disk full"));
        var working = new FakeWriter("y", _ => true);
        var plan = new ExportPlan([new WriterAssignment(throwing, [edit]), new WriterAssignment(working, [edit])], []);

        var result = Exporter.Export(plan, records, null!, "out", "Studio");

        result.Files.ShouldBe(["y.txt"]);
        result.Problems.ShouldHaveSingleItem().ShouldBe("x failed: disk full");
    }

    [Fact]
    public void WritesAFileForEachPluginWhoseRecordsChangeWhenAsked()
    {
        var a = FormKey.Factory("000801:A.esp");
        var b = FormKey.Factory("000802:B.esm");
        var armor = FakeRecords.Armor("PerPlugin", "P");
        var records = new Dictionary<FormKey, IRecordContext> { [a] = armor, [b] = armor };
        var names = new List<(string Name, int Edits)>();
        var writer = new FakeWriter("x", _ => true, r =>
        {
            names.Add((r.Name, r.Edits.Count));
            return new WriteResult([r.Name + ".txt"], []);
        });
        AppliedEdit[] edits =
        [
            new(new SetName(b, "Two"), new ManualOrigin()),
            new(new SetName(a, "One"), new ManualOrigin()),
            new(new AddKeyword(b, new RuntimeKeyword("K")), new ManualOrigin()),
        ];
        var plan = new ExportPlan([new WriterAssignment(writer, edits)], []);

        var result = Exporter.Export(plan, records, null!, "out", "Mine", perPlugin: true);

        names.ShouldBe([("Mine - A", 1), ("Mine - B", 2)]);
        result.Files.ShouldBe(["Mine - A.txt", "Mine - B.txt"]);
    }

    [Fact]
    public void PresetsPickWritersInTheirOrderSkippingUnknownIds()
    {
        var a = new FakeWriter("a", _ => true);
        var b = new FakeWriter("b", _ => true);

        ExportPlan.WritersFor(new ExportPreset("P", ["b", "gone", "a"]), [a, b]).ShouldBe([b, a]);
    }

    private sealed class FakeWriter(string id, Func<Edit, bool> expresses, Func<WriteRequest, WriteResult>? write = null) : IWriter
    {
        public WriterInfo Info { get; } = new(id, id);

        public bool CanExpress(Edit edit, IRecordContext target) => expresses(edit);

        public WriteResult Write(WriteRequest request) => write?.Invoke(request) ?? new WriteResult([$"{id}.txt"], []);
    }
}
