// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class RecordKindsTests
{
    [Theory]
    [InlineData(GameRelease.SkyrimSE)]
    [InlineData(GameRelease.Fallout4)]
    public void ListsEveryConcreteTypeButPlacedReferences(GameRelease release)
    {
        var kinds = RecordKinds.For(release).ToDictionary(k => k.Name);

        var armor = kinds["Armor"];
        armor.Signature.ShouldBe("ARMO");
        armor.Named.ShouldBeTrue();
        armor.Keyworded.ShouldBeTrue();
        kinds.ShouldContainKey("Cell");
        kinds.ShouldContainKey("Npc");
        kinds.ShouldNotContainKey("PlacedObject");
        kinds.ShouldNotContainKey("PlacedNpc");
        kinds.Values.ShouldAllBe(k => !k.Getter.Name.Contains("MajorRecord", StringComparison.Ordinal));
    }

    [Fact]
    public void LeavesOutTypesAPluginCannotList() =>
        RecordKinds.For(GameRelease.Fallout4).ShouldNotContain(k => k.Name == "DualCastData");
}
