// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class CollisionsTests
{
    [Fact]
    public void FindsContradictionsOnly()
    {
        var item = FakeRecords.Armor("Collide", "Collide").FormKey;
        var keyword = new KeywordForm(FakeRecords.Keyword("Kw"));
        var trait = new TraitOrigin("p:t");
        AppliedEdit[] edits =
        [
            new(new Edit(item, new AddKeyword(keyword)), trait),
            new(new Edit(item, new RemoveKeyword(keyword)), new ManualOrigin()),
            new(new Edit(item, new SetName("A")), trait),
            new(new Edit(item, new SetName("B")), trait),
            new(new Edit(item, new SetField(RecordField.Weight, 1)), trait),
            new(new Edit(item, new SetField(RecordField.Weight, 1)), trait),
            new(new Edit(item, new SetField(RecordField.Value, 1)), trait),
            new(new Edit(item, new SetField(RecordField.Value, 2)), trait),
        ];

        Collisions.Find(edits).Select(c => (c.Reason, c.Edits.Count)).ShouldBe(
            [("added and removed", 2), ("named differently", 2), ("set to different values", 2)]);
    }
}
