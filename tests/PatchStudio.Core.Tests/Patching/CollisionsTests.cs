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
            new(new AddKeyword(item, keyword), trait),
            new(new RemoveKeyword(item, keyword), new ManualOrigin()),
            new(new SetName(item, "A"), trait),
            new(new SetName(item, "B"), trait),
            new(new SetField(item, RecordField.Weight, 1), trait),
            new(new SetField(item, RecordField.Weight, 1), trait),
            new(new SetField(item, RecordField.Value, 1), trait),
            new(new SetField(item, RecordField.Value, 2), trait),
        ];

        Collisions.Find(edits).Select(c => (c.Reason, c.Edits.Count)).ShouldBe(
            [("added and removed", 2), ("named differently", 2), ("set to different values", 2)]);
    }
}
