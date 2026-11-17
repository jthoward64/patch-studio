// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class EffectiveRecordTests
{
    [Fact]
    public void EditsApplyInOrderOnTopOfTheLoadOrder()
    {
        var old = FakeRecords.Keyword("Old");
        var added = FakeRecords.Keyword("Added");
        var record = FakeRecords.Armor("Effective", "Iron Helmet", old);
        var other = FakeRecords.Armor("Elsewhere", "Elsewhere").FormKey;
        Edit[] edits =
        [
            new AddKeyword(record.FormKey, new KeywordForm(added)),
            new AddKeyword(record.FormKey, new RuntimeKeyword("SLA_Helmet")),
            new RemoveKeyword(record.FormKey, new KeywordForm(old)),
            new SetName(record.FormKey, "Rusty Helmet"),
            new AddNameTag(record.FormKey, NameTagPosition.Prefix, "[H]"),
            new AddNameTag(record.FormKey, NameTagPosition.Suffix, "(worn)"),
            new SetField(record.FormKey, RecordField.Weight, 3),
            new SetField(record.FormKey, RecordField.Weight, 4),
            new DistributeItem(other, record.FormKey),
            new SetName(other, "Not this one"),
        ];

        var effective = EffectiveRecord.Of(record, edits);

        effective.Keywords.ShouldBe([new KeywordForm(added), new RuntimeKeyword("SLA_Helmet")], ignoreOrder: true);
        effective.Name.ShouldBe("[H] Rusty Helmet (worn)");
        effective.Fields.ShouldBe(new Dictionary<RecordField, double> { [RecordField.Weight] = 4 });
    }
}
