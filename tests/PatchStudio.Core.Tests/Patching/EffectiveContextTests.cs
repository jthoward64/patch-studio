// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class EffectiveContextTests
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
            new Edit(record.FormKey, new AddKeyword(new KeywordForm(added))),
            new Edit(record.FormKey, new AddKeyword(new RuntimeKeyword("SLA_Helmet"))),
            new Edit(record.FormKey, new RemoveKeyword(new KeywordForm(old))),
            new Edit(record.FormKey, new SetName("Rusty Helmet")),
            new Edit(record.FormKey, new AddNameTag(NameTagPosition.Prefix, "[H]")),
            new Edit(record.FormKey, new AddNameTag(NameTagPosition.Suffix, "(worn)")),
            new Edit(record.FormKey, new SetField(RecordField.Weight, 3)),
            new Edit(record.FormKey, new SetField(RecordField.Weight, 4)),
            new Edit(other, new DistributeItem(record.FormKey)),
            new Edit(other, new SetName("Not this one")),
        ];

        var effective = EffectiveContext.Of(record, edits, new TestModlist(GameRelease.SkyrimSE));

        effective.KeywordRefs.ShouldBe([new KeywordForm(added), new RuntimeKeyword("SLA_Helmet")], ignoreOrder: true);
        effective.Name.ShouldBe("[H] Rusty Helmet (worn)");
        effective.ChangedFields.ShouldBe(new Dictionary<RecordField, double> { [RecordField.Weight] = 4 });
    }
}
