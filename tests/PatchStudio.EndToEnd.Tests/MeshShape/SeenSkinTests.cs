// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Assets;
using PatchStudio.Core.MeshShape;
using PatchStudio.Core.Projects;
using Shouldly;
using BodyPart = PatchStudio.Contract.MeshShape.BodyPart;

namespace PatchStudio.EndToEnd.Tests.MeshShape;

/// <summary>Checks from the skin drawn while an armor is worn, against ones from the whole naked body.</summary>
public sealed class SeenSkinTests
{
    private static readonly Aim Out = new(Elevation: 90);

    private static MeshShapeCheck Seen(BodyPart part) => new(new SeenSkin(part), Out, new Cone(), MinDistance: 0, MaxDistance: 15);

    private static MeshShapeCheck Naked(BodyPart part) => new(new SkinArea(part), Out, new Cone(), MinDistance: 0, MaxDistance: 15);

    [Fact]
    public void TheNakedBodyIsSeenOnlyUnderAnArmorOutsideItsSlotsThoughTheMeshesAreTheSame()
    {
        using var game = new SkyrimMo2();
        var race = SkyrimWearers.Race(game, "3ba", "3ba");
        var outfits = game.Mod("Outfits");
        var body = SkyrimWearers.Outfit(game, outfits, race, "executioner/boots_1.nif", BipedObjectFlag.Body).FormKey;
        var feet = SkyrimWearers.Outfit(game, outfits, race, "executioner/boots_1.nif", BipedObjectFlag.Feet).FormKey;
        var session = SkyrimMo2.Open(game.Write(), Project.Of([]));
        var meshShape = new SessionMeshShape(session);
        IReadOnlyList<MeshShapeResult> Of(Mutagen.Bethesda.Plugins.FormKey armor) =>
            meshShape.Check(ListedRecord.Of(session, armor), MaleFemaleGender.Female, [Naked(BodyPart.Belly), Seen(BodyPart.Belly), Naked(BodyPart.Calf), Seen(BodyPart.Calf)]).ShouldNotBeNull();

        ModelAssets.Geometry(session, ModelAssets.Worn(session, ListedRecord.Of(session, feet)).First(f => f.Sex == MaleFemaleGender.Female)).ShouldNotContain(p => p.Shape.Skin && p.Shape.Drawn);
        var shown = Of(feet);
        var hidden = Of(body);

        shown.Select(r => r.Check).ShouldBe([Naked(BodyPart.Belly), Seen(BodyPart.Belly), Naked(BodyPart.Calf), Seen(BodyPart.Calf)]);
        shown[1].Hits.ShouldBe(shown[0].Hits);
        shown[3].Hits.ShouldNotBeNull().ShouldBe(shown[2].Hits);
        shown[3].Hits!.ShouldContain(h => h.Blocked && h.Skin != null);
        hidden[0].Hits.ShouldBe(shown[0].Hits);
        hidden[1].Hits.ShouldBeNull();
        hidden[3].Hits.ShouldBeNull();
    }

    [Fact]
    public void AnArmorsOwnSkinIsSeenWhereItHidesTheNakedBody()
    {
        using var game = new SkyrimMo2();
        var race = SkyrimWearers.Race(game, "3ba", "3ba");
        var armor = SkyrimWearers.Outfit(game, game.Mod("Outfits"), race, "barbarian/torsof_1.nif", BipedObjectFlag.Body).FormKey;
        var session = SkyrimMo2.Open(game.Write(), Project.Of([]));
        var record = ListedRecord.Of(session, armor);

        ModelAssets.Geometry(session, ModelAssets.Worn(session, record).First(f => f.Sex == MaleFemaleGender.Female)).ShouldContain(p => p.Shape.Skin && p.Shape.Drawn);
        var hits = new SessionMeshShape(session).Check(record, MaleFemaleGender.Female, [Seen(BodyPart.Belly)]).ShouldNotBeNull().Single().Hits.ShouldNotBeNull();

        hits.Count(h => h.Skin is not null).ShouldBeGreaterThan(hits.Count * 9 / 10);
        hits.Count(h => h.Blocked).ShouldBeLessThan(hits.Count / 2);
    }
}
