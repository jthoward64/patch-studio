// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.MeshShape;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.MeshShape;

public sealed class SessionMeshShapeTests
{
    [Fact]
    public void CastsLetGoAreCastAgainTheSameAndStillListedForTheirRecords()
    {
        using var game = new SkyrimMo2();
        var race = SkyrimWearers.Race(game, "cbbe", "3ba");
        var outfits = game.Mod("Outfits");
        Armor[] worn =
        [
            SkyrimWearers.Outfit(game, outfits, race, "executioner/body_1.nif", BipedObjectFlag.Body),
            SkyrimWearers.Outfit(game, outfits, race, "guard/cuirassf_1.nif", BipedObjectFlag.Body),
            SkyrimWearers.Outfit(game, outfits, race, "barbarian/torsof_1.nif", BipedObjectFlag.Body),
        ];
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        var kept = new SessionMeshShape(session);
        // every cast outgrows a generation, so each is let go two casts later
        var tight = new SessionMeshShape(session, generation: 1);
        // one body a generation, so bodies are let go and built again too
        var fewBodies = new SessionMeshShape(session, generation: 1, bodies: 1);
        var armors = worn.Select(a => ListedRecord.Of(session, a.FormKey)).ToList();

        foreach (var region in new[] { BodyRegion.Chest, BodyRegion.Belly })
        {
            foreach (var armor in armors)
            {
                Covered.Share(tight, armor, region).ShouldBe(Covered.Share(kept, armor, region));
                Covered.Share(fewBodies, armor, region).ShouldBe(Covered.Share(kept, armor, region));
            }
        }
        foreach (var armor in armors)
        {
            var again = tight.Results(armor, MaleFemaleGender.Female).SelectMany(r => r.Hits ?? []).ToList();
            again.ShouldNotBeEmpty();
            again.ShouldBe(kept.Results(armor, MaleFemaleGender.Female).SelectMany(r => r.Hits ?? []));
        }
    }

    [Theory]
    [InlineData("MO2/mods/Meshes/meshes/test/guard/cuirassf_1.nif")]
    [InlineData("MO2/mods/Bodies/meshes/actors/character/character assets/femalebody_1.nif")]
    public void AMeshThatCouldNotBeOpenedOnceIsReadWhenAskedAgain(string mesh)
    {
        using var game = new SkyrimMo2();
        var race = SkyrimWearers.Race(game, "cbbe", "3ba");
        var armor = SkyrimWearers.Outfit(game, game.Mod("Outfits"), race, "guard/cuirassf_1.nif", BipedObjectFlag.Body);
        var session = SkyrimMo2.Open(game.Write(), Project.Of([]));
        var meshShape = new SessionMeshShape(session);
        var record = ListedRecord.Of(session, armor.FormKey);
        var (path, aside) = (game.Tree.Path(mesh), game.Tree.Path("aside.nif"));
        File.Move(path, aside);
        Should.Throw<IOException>(() => Covered.Share(meshShape, record, BodyRegion.Chest));

        File.Move(aside, path);

        Covered.Share(meshShape, record, BodyRegion.Chest).ShouldBe(Covered.Share(new SessionMeshShape(session), record, BodyRegion.Chest));
    }

    [Fact]
    public void ARecordsResultsAreOnlyThoseAskedSinceTheProjectsEditsLastChanged()
    {
        using var game = new SkyrimMo2();
        var race = SkyrimWearers.Race(game, "cbbe", "3ba");
        var armor = SkyrimWearers.Outfit(game, game.Mod("Outfits"), race, "guard/cuirassf_1.nif", BipedObjectFlag.Body);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        var meshShape = new SessionMeshShape(session);
        var fresh = new SessionMeshShape(session);
        var record = ListedRecord.Of(session, armor.FormKey);
        _ = Covered.Share(meshShape, record, BodyRegion.Chest);
        meshShape.Results(record, MaleFemaleGender.Female).ShouldNotBeEmpty();

        session.Do([new AddRule(new Contract.Edits.Edit(armor.FormKey, new Contract.Edits.SetName("Worn Cuirass")))]);

        meshShape.Results(record, MaleFemaleGender.Female).ShouldBeEmpty();
        _ = Covered.Share(meshShape, record, BodyRegion.Belly);
        _ = Covered.Share(fresh, record, BodyRegion.Belly);
        meshShape.Results(record, MaleFemaleGender.Female).SelectMany(r => r.Hits ?? []).ShouldBe(fresh.Results(record, MaleFemaleGender.Female).SelectMany(r => r.Hits ?? []));
    }
}
