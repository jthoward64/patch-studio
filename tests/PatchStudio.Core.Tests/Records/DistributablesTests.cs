// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class DistributablesTests
{
    [Theory]
    [InlineData("Armor", "Npcs,Worn,LeveledList,Container,FormList")]
    [InlineData("LeveledItem", "Npcs,Worn,LeveledList,Container,FormList")]
    [InlineData("Weapon", "Npcs,LeveledList,Container,FormList")]
    [InlineData("Faction", "Npcs,FormList")]
    [InlineData("Perk", "Npcs,FormList")]
    [InlineData("Spell", "Npcs,LeveledList,FormList")]
    [InlineData("Shout", "Npcs,LeveledList,FormList")]
    [InlineData("Npc", "LeveledList,FormList")]
    [InlineData("LeveledNpc", "LeveledList,FormList")]
    [InlineData("Keyword", "FormList")]
    public void ASkyrimRecordGoesWhereTheGamesRecordsHoldItAndAnyIntoAFormList(string recordType, string places)
    {
        var kind = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == recordType);

        string.Join(',', Distributables.Places(GameRelease.SkyrimSE, kind)).ShouldBe(places);
    }

    [Fact]
    public void EachPlaceOffersTheTypesHoldingTheRecordWornOnesBeingOutfitsAndItemLists()
    {
        var kinds = RecordKinds.For(GameRelease.SkyrimSE);
        RecordKind Kind(string name) => kinds.Single(k => k.Name == name);

        Distributables.Targets(GameRelease.SkyrimSE, Kind("Armor"), DistributionPlace.Worn).ShouldBe(["LeveledItem", "Outfit"], ignoreOrder: true);
        Distributables.Targets(GameRelease.SkyrimSE, Kind("Armor"), DistributionPlace.LeveledList).ShouldBe(["LeveledItem"]);
        Distributables.Targets(GameRelease.SkyrimSE, Kind("Spell"), DistributionPlace.LeveledList).ShouldBe(["LeveledSpell"]);
        Distributables.Targets(GameRelease.SkyrimSE, Kind("Npc"), DistributionPlace.LeveledList).ShouldBe(["LeveledNpc"]);
        Distributables.Targets(GameRelease.SkyrimSE, Kind("Armor"), DistributionPlace.Container).ShouldBe(["Container"]);
        Distributables.Targets(GameRelease.SkyrimSE, Kind("Armor"), DistributionPlace.Npcs).ShouldBeEmpty();
        Distributables.Targets(GameRelease.SkyrimSE, Kind("Keyword"), DistributionPlace.FormList).ShouldBe(["FormList"]);
    }

    [Fact]
    public void AFallout4SpellHasNoLeveledListToGoInto()
    {
        var kinds = RecordKinds.For(GameRelease.Fallout4);

        Distributables.Places(GameRelease.Fallout4, kinds.Single(k => k.Name == "Spell")).ShouldBe([DistributionPlace.Npcs, DistributionPlace.FormList]);
        Distributables.Places(GameRelease.Fallout4, kinds.Single(k => k.Name == "Armor")).ShouldBe([DistributionPlace.Npcs, DistributionPlace.Worn, DistributionPlace.LeveledList, DistributionPlace.Container, DistributionPlace.FormList]);
    }

    [Fact]
    public void AGivenRecordsPlaceFollowsItsType()
    {
        Distributables.PlaceOf("Outfit").ShouldBe(DistributionPlace.Worn);
        Distributables.PlaceOf("LeveledSpell").ShouldBe(DistributionPlace.LeveledList);
        Distributables.PlaceOf("Container").ShouldBe(DistributionPlace.Container);
        Distributables.PlaceOf("Npc").ShouldBe(DistributionPlace.Npcs);
        Distributables.PlaceOf("FormList").ShouldBe(DistributionPlace.FormList);
        Distributables.PlaceOf("Armor").ShouldBeNull();
    }

    [Fact]
    public void AnNpcsInventoryHoldsEveryItemTypeAndItemListAndNothingElse()
    {
        var held = Distributables.HeldBy(GameRelease.SkyrimSE, "Npc", RecordKinds.For(GameRelease.SkyrimSE)).Select(k => k.Name).ToList();

        held.ShouldBe(
            ["AlchemicalApparatus", "Ammunition", "Armor", "Book", "Ingestible", "Ingredient", "Key", "LeveledItem", "Light", "MiscItem", "Scroll", "SoulGem", "Weapon"],
            ignoreOrder: true);
        Distributables.HeldBy(GameRelease.SkyrimSE, "Faction", RecordKinds.For(GameRelease.SkyrimSE)).ShouldBeEmpty();
    }
}
