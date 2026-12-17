// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.MeshShape;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.MeshShape;

public sealed class SkyrimMeshShapeTests
{
    public static TheoryData<string, string> Wearers { get; } = WearerMatrix.Of(["cbbe", "3ba", "bhunp"], ["3ba", "bhunp"]);

    [Theory]
    [MemberData(nameof(Wearers))]
    public void OutfitsCoverWhatTheyShouldOnEveryBodyAndSkeleton(string body, string skeleton)
    {
        using var game = new SkyrimMo2();
        var race = SkyrimWearers.Race(game, body, skeleton);
        var outfits = game.Mod("Outfits");
        var executioner = SkyrimWearers.Outfit(game, outfits, race, "executioner/body_1.nif", BipedObjectFlag.Body);
        var hood = SkyrimWearers.Outfit(game, outfits, race, "executioner/hood_1.nif", BipedObjectFlag.Hair);
        var boots = SkyrimWearers.Outfit(game, outfits, race, "executioner/boots_1.nif", BipedObjectFlag.Feet);
        var guard = SkyrimWearers.Outfit(game, outfits, race, "guard/cuirassf_1.nif", BipedObjectFlag.Body);
        var barbarian = SkyrimWearers.Outfit(game, outfits, race, "barbarian/torsof_1.nif", BipedObjectFlag.Body);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        var meshShape = new SessionMeshShape(session);
        double Share(Armor armor, BodyRegion region) => Covered.Share(meshShape, ListedRecord.Of(session, armor.FormKey), region);

        Covered.Skin(meshShape, ListedRecord.Of(session, executioner.FormKey), BodyRegion.Chest).ShouldBe(1);
        Share(executioner, BodyRegion.Chest).ShouldBe(1);
        Share(executioner, BodyRegion.Belly).ShouldBe(1);
        Share(executioner, BodyRegion.LeftThigh).ShouldBeGreaterThan(0.9);
        Share(executioner, BodyRegion.LeftCalf).ShouldBeLessThan(0.2);
        Share(guard, BodyRegion.Chest).ShouldBe(1);
        Share(guard, BodyRegion.Belly).ShouldBe(1);
        Share(guard, BodyRegion.LeftCalf).ShouldBe(0);
        Share(barbarian, BodyRegion.Chest).ShouldBeInRange(0.25, 0.75);
        Share(barbarian, BodyRegion.Belly).ShouldBe(0);
        Share(barbarian, BodyRegion.LeftThigh).ShouldBeGreaterThan(0.5);
        Share(hood, BodyRegion.Neck).ShouldBeGreaterThan(0.9);
        Share(hood, BodyRegion.Belly).ShouldBe(0);
        Share(hood, BodyRegion.LeftThigh).ShouldBe(0);
        Share(boots, BodyRegion.LeftCalf).ShouldBe(1);
        Share(boots, BodyRegion.RightCalf).ShouldBe(1);
        Share(boots, BodyRegion.LeftThigh).ShouldBe(0);
        Share(boots, BodyRegion.Chest).ShouldBe(0);
    }

    [Fact]
    public void AnArmorIsMeasuredAsTheDefaultPlayerRaceWearsItNotWithAnotherRacesAddon()
    {
        using var game = new SkyrimMo2();
        var nord = SkyrimWearers.Race(game, "3ba", "3ba", new FormKey(game.Master.ModKey, 0x013746));
        var orc = game.Master.Races.AddNew("OrcRace");
        orc.Flags = Race.Flag.Playable;
        var outfits = game.Mod("Outfits");
        var armor = SkyrimWearers.Outfit(game, outfits, nord, "barbarian/torsof_1.nif", BipedObjectFlag.Body);
        armor.Armature.Add(SkyrimWearers.Outfit(game, outfits, orc, "guard/cuirassf_1.nif", BipedObjectFlag.Body).Armature.Single());
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));

        Covered.Share(new SessionMeshShape(session), ListedRecord.Of(session, armor.FormKey), BodyRegion.Belly).ShouldBe(0);
    }
}
