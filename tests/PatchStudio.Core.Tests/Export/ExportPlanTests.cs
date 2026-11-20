// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

public sealed class ExportPlanTests
{
    [Fact]
    public void WithoutChoicesEachEditGoesToTheFirstWriterThatCanExpressIt()
    {
        var armor = FakeRecords.Armor("A", "A");
        var records = new Dictionary<FormKey, IRecordContext> { [armor.FormKey] = armor };
        var keyword = AppliedEdit.Manual(new Edit(armor.FormKey, new AddKeyword(new RuntimeKeyword("K"))));
        var name = AppliedEdit.Manual(new Edit(armor.FormKey, new SetName("B")));
        var missing = AppliedEdit.Manual(new Edit(FormKey.Factory("000001:Gone.esp"), new SetName("C")));
        var keywords = new FakeWriter("kid", e => e.Change is AddKeyword);
        var anything = new FakeWriter("esp", _ => true);
        var broken = new FakeWriter("broken", _ => throw new InvalidOperationException("bad"));

        var plan = ExportPlan.Make([keyword, name, missing], [broken, keywords, anything], records, chosen: null);

        Shape(plan).ShouldBe([$"kid: {keyword.Edit}", $"esp: {name.Edit}"]);
        plan.Unexpressed.ShouldBe([missing]);
        plan.Causes[missing].ShouldBe(UnexpressedCause.RecordMissing);
        plan.NotExported.ShouldBeEmpty();
        plan.Choices.ShouldBeEmpty();
    }

    [Fact]
    public void WithChoicesEveryKindStartsNotExportedAndAChosenWriterWritesItAlone()
    {
        var armor = FakeRecords.Armor("Chosen", "A");
        var records = new Dictionary<FormKey, IRecordContext> { [armor.FormKey] = armor };
        var plain = AppliedEdit.Manual(new Edit(armor.FormKey, new AddKeyword(new RuntimeKeyword("Plain"))));
        var odd = AppliedEdit.Manual(new Edit(armor.FormKey, new AddKeyword(new RuntimeKeyword("Odd~"))));
        var removal = AppliedEdit.Manual(new Edit(armor.FormKey, new RemoveKeyword(new RuntimeKeyword("Gone"))));
        var kid = new FakeWriter("kid", e => e.Change is AddKeyword { Keyword: RuntimeKeyword { EditorId: "Plain" } });
        var skypatcher = new FakeWriter("skypatcher", e => e.Change is AddKeyword or RemoveKeyword);
        var adds = new EditType(nameof(AddKeyword), "Armor");
        var removes = new EditType(nameof(RemoveKeyword), "Armor");
        ExportPlan Plan(Dictionary<EditType, string> chosen) => ExportPlan.Make([plain, odd, removal], [kid, skypatcher], records, chosen);

        var none = Plan([]);
        var toKid = Plan(new() { [adds] = "kid", [removes] = "skypatcher" });
        var toSkyPatcher = Plan(new() { [adds] = "skypatcher" });
        var toGone = Plan(new() { [adds] = "gone" });

        none.Assignments.ShouldBeEmpty();
        none.NotExported.ShouldBe([plain, odd, removal]);
        none.Unexpressed.ShouldBeEmpty();
        none.Choices.Select(c => $"{c.Type.Kind}/{c.Type.RecordType}: {string.Join(", ", c.Writers.Select(w => w.Info.Id))} -> {c.Chosen?.Info.Id} x{c.Count}")
            .ShouldBe(["AddKeyword/Armor: kid, skypatcher ->  x2", "RemoveKeyword/Armor: skypatcher ->  x1"]);
        Shape(toKid).ShouldBe([$"kid: {plain.Edit}", $"skypatcher: {removal.Edit}"]);
        toKid.Unexpressed.ShouldBe([odd]);
        toKid.Causes[odd].ShouldBe(UnexpressedCause.NotByFormat);
        toKid.NotExported.ShouldBeEmpty();
        toKid.Choices.Select(c => c.Chosen).ShouldBe([kid, skypatcher]);
        Shape(toSkyPatcher).ShouldBe([$"skypatcher: {plain.Edit}, {odd.Edit}"]);
        toSkyPatcher.NotExported.ShouldBe([removal]);
        toGone.NotExported.ShouldBe(none.NotExported);
    }

    [Fact]
    public void AnEditOfAKindNoFormatWritesIsLeftOutAsSuchWithOrWithoutChoices()
    {
        var armor = FakeRecords.Armor("Unwritable", "A");
        var records = new Dictionary<FormKey, IRecordContext> { [armor.FormKey] = armor };
        var name = AppliedEdit.Manual(new Edit(armor.FormKey, new SetName("B")));
        var keywords = new FakeWriter("kid", e => e.Change is AddKeyword);

        foreach (var plan in new[] { ExportPlan.Make([name], [keywords], records, chosen: null), ExportPlan.Make([name], [keywords], records, new Dictionary<EditType, string>()) })
        {
            plan.Unexpressed.ShouldBe([name]);
            plan.Causes[name].ShouldBe(UnexpressedCause.NoFormat);
        }
    }

    [Fact]
    public void KeepsARecordsNameEditsOnOneWriter()
    {
        var armor = FakeRecords.Armor("PlanName", "A");
        var records = new Dictionary<FormKey, IRecordContext> { [armor.FormKey] = armor };
        var tag = AppliedEdit.Manual(new Edit(armor.FormKey, new AddNameTag(NameTagPosition.Suffix, "[X]")));
        var keyword = AppliedEdit.Manual(new Edit(armor.FormKey, new AddKeyword(new RuntimeKeyword("K"))));
        var name = AppliedEdit.Manual(new Edit(armor.FormKey, new SetName("A:B")));
        var tagsOnly = new FakeWriter("skypatcher", e => e.Change is AddNameTag or AddKeyword);
        var anything = new FakeWriter("esp", _ => true);

        var plan = ExportPlan.Make([tag, keyword, name], [tagsOnly, anything], records, chosen: null);
        var chosen = ExportPlan.Make([tag, keyword, name], [tagsOnly, anything], records, new Dictionary<EditType, string> { [new EditType(EditType.Name, "Armor")] = "skypatcher" });

        Shape(plan).ShouldBe([$"skypatcher: {keyword.Edit}", $"esp: {tag.Edit}, {name.Edit}"]);
        plan.Unexpressed.ShouldBeEmpty();
        chosen.Unexpressed.ShouldBe([tag, name]);
        chosen.Unexpressed.Select(e => chosen.Causes[e]).ShouldAllBe(c => c == UnexpressedCause.NotByFormat);
        chosen.NotExported.ShouldBe([keyword]);
    }

    [Fact]
    public void ReportsAWriterThatThrowsAndRunsTheRest()
    {
        var armor = FakeRecords.Armor("A", "A");
        var records = new Dictionary<FormKey, IRecordContext> { [armor.FormKey] = armor };
        var edit = AppliedEdit.Manual(new Edit(armor.FormKey, new SetName("B")));
        var throwing = new FakeWriter("x", _ => true, _ => throw new InvalidOperationException("disk full"));
        var working = new FakeWriter("y", _ => true);
        var plan = new ExportPlan([new WriterAssignment(throwing, [edit]), new WriterAssignment(working, [edit])], [], [], []);

        var result = Exporter.Export(plan, records, null!, "out", "Studio", groupOf: null);

        result.Files.ShouldBe(["y.txt"]);
        result.Problems.ShouldBe([new WriterFailed(throwing.Info, new Failed("disk full"))]);
    }

    [Fact]
    public void WithGroupsEachWriterWritesABatchPerGroupAndPatchedPluginAndAOneFileWriterOne()
    {
        var a = FormKey.Factory("000801:A.esp");
        var b = FormKey.Factory("000802:B.esm");
        var armor = FakeRecords.Armor("PerGroup", "P");
        var records = new Dictionary<FormKey, IRecordContext> { [a] = armor, [b] = armor };
        var batches = new List<(string Name, string? Group, ModKey? Plugin, int Edits)>();
        WriteResult Record(WriteRequest r)
        {
            batches.Add((r.Name, r.Group, r.Plugin, r.Edits.Count));
            return new WriteResult([r.Name + ".txt"], []);
        }
        var split = new FakeWriter("split", _ => true, Record);
        var whole = new FakeWriter("whole", _ => true, Record, oneFile: true);
        AppliedEdit[] edits =
        [
            new(new Edit(b, new AddKeyword(new RuntimeKeyword("K"))), new ProjectOrigin(new Rule(new FormIs(b), [new HasTrait("outfit:SLA_K")]), "outfit:SLA_K")),
            AppliedEdit.Manual(new Edit(a, new SetName("One"))),
            new(new Edit(a, new AddKeyword(new RuntimeKeyword("L"))), new ProjectOrigin(new Rule(new FormIs(a), [new HasTrait("outfit:SLA_L")]), "outfit:SLA_L")),
            AppliedEdit.Manual(new Edit(b, new SetName("Two"))),
        ];
        var plan = new ExportPlan([new WriterAssignment(split, edits), new WriterAssignment(whole, edits)], [], [], []);

        var result = Exporter.Export(plan, records, null!, "out", "Mine", o => o is ProjectOrigin { ByHand: false } ? "S:LA" : "Manual");

        batches.ShouldBe(
        [
            ("Manual - A.esp", "Manual", a.ModKey, 1),
            ("Manual - B.esm", "Manual", b.ModKey, 1),
            ("S_LA - A.esp", "S_LA", a.ModKey, 1),
            ("S_LA - B.esm", "S_LA", b.ModKey, 1),
            ("Mine", null, null, 4),
        ]);
        result.Files.ShouldBe(["Manual - A.esp.txt", "Manual - B.esm.txt", "S_LA - A.esp.txt", "S_LA - B.esm.txt", "Mine.txt"]);
    }

    private static IEnumerable<string> Shape(ExportPlan plan) =>
        plan.Assignments.Select(a => $"{a.Writer.Info.Id}: {string.Join(", ", a.Edits.Select(e => e.Edit))}");

    private sealed class FakeWriter(string id, Func<Edit, bool> expresses, Func<WriteRequest, WriteResult>? write = null, bool oneFile = false) : IWriter
    {
        public WriterInfo Info { get; } = new(id, id, OneFile: oneFile);

        public bool CanExpress(Edit edit, IRecordContext target) => expresses(edit);

        public WriteResult Write(WriteRequest request) => write?.Invoke(request) ?? new WriteResult([$"{id}.txt"], []);
    }
}
