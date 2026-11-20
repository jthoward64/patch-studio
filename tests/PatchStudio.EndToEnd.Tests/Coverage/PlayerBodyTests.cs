// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Coverage;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.Coverage;

/// <summary>The naked body built ahead when a project opens, against the one an armor on the player race is measured over.</summary>
public sealed class PlayerBodyTests
{
    [Fact]
    public void ThePlayerRacesBodyBuiltAheadIsTheOneItsArmorsAreMeasuredOver()
    {
        using var game = new SkyrimMo2();
        var race = SkyrimWearers.Race(game, "3ba", "3ba", new Mutagen.Bethesda.Plugins.FormKey(game.Master.ModKey, 0x013746));
        var guard = SkyrimWearers.Outfit(game, game.Mod("Outfits"), race, "guard/cuirassf_1.nif", BipedObjectFlag.Body).FormKey;
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        var armor = ListedRecord.Of(session, guard);

        var naked = ModelAssets.PlayerNaked(session);
        ((SessionCoverage)session.Modlist.Coverage!).Prepare();

        naked.ShouldNotBeEmpty();
        naked.ShouldBe(ModelAssets.Naked(session, armor));
        CoverageDebug.Results(session, armor, MaleFemaleGender.Female).ShouldContain(r => r.Hits != null && r.Hits.Any(h => h.Skin != null));
    }
}
