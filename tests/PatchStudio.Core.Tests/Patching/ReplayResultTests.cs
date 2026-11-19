// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ReplayResultTests
{
    private static readonly FormKey Cuirass = FormKey.Factory("000801:Base.esm");
    private static readonly FormKey Boots = FormKey.Factory("000802:Base.esm");

    [Fact]
    public void TheEditsByRecordAreBuiltOnceAndACopyWithOtherEditsHasItsOwnWhileEqualityStaysTheRecords()
    {
        var named = AppliedEdit.Manual(new Edit(Cuirass, new SetName("Plate")));
        var light = AppliedEdit.Manual(new Edit(Cuirass, new SetField(RecordField.Weight, 1)));
        var replay = new ReplayResult(
            [named, light], new Dictionary<FormKey, IReadOnlyDictionary<string, string?>>(), [], new Dictionary<FormKey, IReadOnlySet<string>>(), new Dictionary<FormKey, FlagKind>());
        var unread = replay with { };

        var on = replay.EditsOn;

        on[Cuirass].ShouldBe([named, light]);
        on.Contains(Boots).ShouldBeFalse();
        replay.EditsOn.ShouldBeSameAs(on);
        (replay with { Problems = [] }).EditsOn.ShouldBeSameAs(on);
        var other = replay with { Edits = [AppliedEdit.Manual(new Edit(Boots, new SetName("Shoes")))] };
        other.EditsOn[Boots].Count().ShouldBe(1);
        other.EditsOn.Contains(Cuirass).ShouldBeFalse();
        unread.ShouldBe(replay);
        unread.GetHashCode().ShouldBe(replay.GetHashCode());
    }
}
