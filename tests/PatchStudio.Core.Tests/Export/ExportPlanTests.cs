// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

public sealed class ExportPlanTests
{
    [Fact]
    public void EachTargetsEditsGoToItsWriterAloneAndWhatItCannotWriteIsLeftOutWithWhy()
    {
        var armor = FakeRecords.Armor("A", "A");
        var records = new Dictionary<FormKey, IRecordContext> { [armor.FormKey] = armor };
        var keyword = AppliedEdit.Manual(new Edit(armor.FormKey, new AddKeyword(new RuntimeKeyword("K"))));
        var name = AppliedEdit.Manual(new Edit(armor.FormKey, new SetName("B")));
        var missing = AppliedEdit.Manual(new Edit(FormKey.Factory("000001:Gone.esp"), new SetName("C")));
        var uninstalled = AppliedEdit.Manual(new Edit(armor.FormKey, new SetName("D")));
        var kid = new FakeWriter("kid", e => e.Change is AddKeyword);
        var anything = new FakeWriter("esp", _ => true);
        var broken = new FakeWriter("broken", _ => throw new InvalidOperationException("bad"));

        var plan = ExportPlan.For([(kid, [keyword, name]), (anything, [missing]), (broken, [keyword]), (null, [uninstalled])], records);

        Shape(plan).ShouldBe([$"kid: {keyword.Edit}"]);
        plan.Unexpressed.ShouldBe([name, missing, keyword, uninstalled]);
        plan.Unexpressed.Select(e => plan.Causes[e]).ShouldBe(
            [UnexpressedCause.NotByFormat, UnexpressedCause.RecordMissing, UnexpressedCause.NotByFormat, UnexpressedCause.NoFormat]);
    }

    [Fact]
    public void TheTargetThatCreatesRecordsWritesWhenTheProjectCreatesSomeEvenWithoutEdits()
    {
        var created = new PatchStudio.Core.Records.RecordContext(FakeRecords.Armor("Made", "M").Record, "Armor", ProjectRecords.Plugin, _ => null);
        var records = new Dictionary<FormKey, IRecordContext> { [created.FormKey] = created };
        var kid = new FakeWriter("kid", _ => true);
        var plugin = new FakeWriter("esp", _ => true, creates: true);

        Shape(ExportPlan.For([(kid, []), (plugin, [])], records)).ShouldBe(["esp: "]);
    }

    [Fact]
    public void ReportsAWriterThatThrowsAndRunsTheRest()
    {
        var armor = FakeRecords.Armor("A", "A");
        var records = new Dictionary<FormKey, IRecordContext> { [armor.FormKey] = armor };
        var edit = AppliedEdit.Manual(new Edit(armor.FormKey, new SetName("B")));
        var throwing = new FakeWriter("x", _ => true, _ => throw new InvalidOperationException("disk full"));
        var working = new FakeWriter("y", _ => true);
        var plan = new ExportPlan([new WriterAssignment(throwing, [edit]), new WriterAssignment(working, [edit])], []);

        var result = Exporter.Export(plan, records, null!, new MemoryFiles(), _ => "Studio");

        result.Files.ShouldBe(["y.txt"]);
        result.Problems.ShouldBe([new WriterFailed(throwing.Info, new Failed("disk full"))]);
    }

    [Fact]
    public void EachWriterWritesItsEditsInOneFileUnderItsName()
    {
        var armor = FakeRecords.Armor("Named", "N");
        var records = new Dictionary<FormKey, IRecordContext> { [armor.FormKey] = armor };
        var requests = new List<(string Name, int Edits)>();
        WriteResult Record(WriteRequest r)
        {
            requests.Add((r.Name, r.Edits.Count));
            return new WriteResult([r.Name + ".txt"], []);
        }
        var kid = new FakeWriter("kid", _ => true, Record);
        var plugin = new FakeWriter("esp", _ => true, Record);
        AppliedEdit[] edits = [AppliedEdit.Manual(new Edit(armor.FormKey, new SetName("One"))), AppliedEdit.Manual(new Edit(armor.FormKey, new AddKeyword(new RuntimeKeyword("K"))))];
        var plan = new ExportPlan([new WriterAssignment(kid, edits), new WriterAssignment(plugin, edits[..1])], []);

        var result = Exporter.Export(plan, records, null!, new MemoryFiles(), w => w.Info.Id == "kid" ? "Keywords" : "Patch");

        requests.ShouldBe([("Keywords", 2), ("Patch", 1)]);
        result.Files.ShouldBe(["Keywords.txt", "Patch.txt"]);
    }

    private static IEnumerable<string> Shape(ExportPlan plan) =>
        plan.Assignments.Select(a => $"{a.Writer.Info.Id}: {string.Join(", ", a.Edits.Select(e => e.Edit))}");

    private sealed class FakeWriter(string id, Func<Edit, bool> expresses, Func<WriteRequest, WriteResult>? write = null, bool creates = false) : IWriter
    {
        public WriterInfo Info { get; } = new(id, id, CreatesRecords: creates);

        public bool CanExpress(Edit edit, IRecordContext target) => expresses(edit);

        public WriteResult Write(WriteRequest request) => write?.Invoke(request) ?? new WriteResult([$"{id}.txt"], []);
    }
}
