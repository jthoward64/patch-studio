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

    [Theory]
    [InlineData("ActorValueInformation", "Actor Value Information")]
    [InlineData("LeveledNpc", "Leveled NPC")]
    [InlineData("Npc", "NPC")]
    [InlineData("MiscItem", "Misc Item")]
    [InlineData("AcousticSpace", "Acoustic Space")]
    public void LabelsATypeByTheWordsOfItsName(string name, string label) => RecordKindLabels.Of(name).ShouldBe(label);

    [Theory]
    [InlineData(GameRelease.SkyrimSE)]
    [InlineData(GameRelease.Fallout4)]
    public void OffersTheTypesPatchesOftenChangeFirstEachPartByItsOwnUniqueLabel(GameRelease release)
    {
        var kinds = RecordKinds.For(release);

        kinds.Select(k => k.Label).ShouldBeUnique();
        kinds.ShouldAllBe(k => k.Label.Length > 0);
        var common = kinds.TakeWhile(k => k.Common).ToList();
        foreach (var name in new[] { "Armor", "Weapon", "Npc", "Cell", "Outfit", "LeveledItem", "LeveledNpc", "Container" })
        {
            common.ShouldContain(k => k.Name == name);
        }
        kinds.Skip(common.Count).ShouldAllBe(k => !k.Common);
        common.Select(k => k.Label).ShouldBe(common.Select(k => k.Label).Order(StringComparer.Ordinal));
        kinds.Skip(common.Count).Select(k => k.Label).ShouldBe(kinds.Skip(common.Count).Select(k => k.Label).Order(StringComparer.Ordinal));
    }
}
