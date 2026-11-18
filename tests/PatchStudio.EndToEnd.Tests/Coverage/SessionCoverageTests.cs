// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Coverage;
using PatchStudio.Core.Coverage;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.Coverage;

public sealed class SessionCoverageTests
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
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        var kept = new SessionCoverage(session);
        // every cast outgrows a generation, so each is let go two casts later
        var tight = new SessionCoverage(session, generation: 1);
        // one body a generation, so bodies are let go and built again too
        var fewBodies = new SessionCoverage(session, generation: 1, bodies: 1);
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

    [Fact]
    public void ARecordsResultsAreOnlyThoseAskedSinceTheProjectsEditsLastChanged()
    {
        using var game = new SkyrimMo2();
        var race = SkyrimWearers.Race(game, "cbbe", "3ba");
        var armor = SkyrimWearers.Outfit(game, game.Mod("Outfits"), race, "guard/cuirassf_1.nif", BipedObjectFlag.Body);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        var coverage = new SessionCoverage(session);
        var fresh = new SessionCoverage(session);
        var record = ListedRecord.Of(session, armor.FormKey);
        _ = Covered.Share(coverage, record, BodyRegion.Chest);
        coverage.Results(record, MaleFemaleGender.Female).ShouldNotBeEmpty();

        session.Do([new AddRule(new Contract.Edits.Edit(armor.FormKey, new Contract.Edits.SetName("Worn Cuirass")))]);

        coverage.Results(record, MaleFemaleGender.Female).ShouldBeEmpty();
        _ = Covered.Share(coverage, record, BodyRegion.Belly);
        _ = Covered.Share(fresh, record, BodyRegion.Belly);
        coverage.Results(record, MaleFemaleGender.Female).SelectMany(r => r.Hits ?? []).ShouldBe(fresh.Results(record, MaleFemaleGender.Female).SelectMany(r => r.Hits ?? []));
    }
}
