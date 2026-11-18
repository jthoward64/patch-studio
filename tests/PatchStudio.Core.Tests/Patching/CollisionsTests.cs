// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Contract.Rules;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class CollisionsTests
{
    [Fact]
    public void FindsContradictionsOnly()
    {
        var item = FakeRecords.Armor("Collide", "Collide").FormKey;
        var keyword = new KeywordForm(FakeRecords.Keyword("Kw"));
        var trait = new ProjectOrigin(new Rule(new FormIs(FakeRecords.Keyword("T")), [new HasTrait("p:t")]), "p:t");
        var cell = FakeRecords.Keyword("CellA");
        var other = FakeRecords.Keyword("CellB");
        var town = FakeRecords.Keyword("Town");
        AppliedEdit[] edits =
        [
            new(new Edit(item, new AddKeyword(keyword)), trait),
            AppliedEdit.Manual(new Edit(item, new RemoveKeyword(keyword))),
            new(new Edit(item, new SetName("A")), trait),
            new(new Edit(item, new SetName("B")), trait),
            new(new Edit(item, new SetField(RecordField.Weight, 1)), trait),
            new(new Edit(item, new SetField(RecordField.Weight, 1)), trait),
            new(new Edit(item, new SetField(RecordField.Value, 1)), trait),
            new(new Edit(item, new SetField(RecordField.Value, 2)), trait),
            new(new Edit(cell, new SetLink(RecordLink.Location, town)), trait),
            new(new Edit(cell, new SetLink(RecordLink.Location, town)), trait),
            new(new Edit(other, new SetLink(RecordLink.Location, town)), trait),
            AppliedEdit.Manual(new Edit(other, new SetLink(RecordLink.Location, null))),
        ];

        Collisions.Find(edits).Select(c => (c.Reason, c.Edits.Count)).ShouldBe(
            [("added and removed", 2), ("named differently", 2), ("set to different values", 2), ("linked to different records", 2)]);
    }

    [Fact]
    public void ChangesThatBuildOnAPartAndWhereAnEntryLandsAreNotContradictions()
    {
        var item = FakeRecords.Armor("Build", "Build").FormKey;
        var list = FakeRecords.Keyword("List");
        var form = FakeRecords.Keyword("Entry");
        var gone = FakeRecords.Keyword("Gone");
        var trait = new ProjectOrigin(new Rule(new FormIs(FakeRecords.Keyword("T")), [new HasTrait("p:t")]), "p:t");
        AppliedEdit[] edits =
        [
            new(new Edit(item, new SetField(RecordField.Value, 5)), trait),
            new(new Edit(item, new AddToField(RecordField.Value, 2)), trait),
            new(new Edit(item, new MultiplyField(RecordField.Value, 2)), trait),
            new(new Edit(item, new SetName("Helm")), trait),
            new(new Edit(item, new AddNameTag(NameTagPosition.Prefix, "[H]")), trait),
            new(new Edit(list, new AddEntry(RecordList.Factions, form, 1)), trait),
            new(new Edit(list, new AddEntry(RecordList.Factions, form, 2)), trait),
            new(new Edit(list, new AddEntry(RecordList.Factions, gone, 1)), trait),
            new(new Edit(list, new RemoveEntry(RecordList.Factions, gone)), trait),
        ];

        Collisions.Find(edits).Select(c => (c.Reason, c.Edits.Count)).ShouldBe([("list entry added and removed", 2)]);
    }
}
