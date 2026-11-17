// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Coverage;
using PatchStudio.Core.Coverage;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.Coverage;

public sealed class SkyrimCoverageTests
{
    private const string Assets = @"actors\character\character assets\";

    public static TheoryData<string, string> Wearers { get; } = Matrix(["cbbe", "3ba", "bhunp"], ["3ba", "bhunp"]);

    [Theory]
    [MemberData(nameof(Wearers))]
    public void OutfitsCoverWhatTheyShouldOnEveryBodyAndSkeleton(string body, string skeleton)
    {
        Assert.SkipWhen(body == "bhunp", "BHUNP's undrawn Virtual* collision shapes are cast against as cloth");
        using var game = new SkyrimMo2();
        var race = Race(game, body, skeleton);
        var outfits = game.Mod("Outfits");
        var executioner = Outfit(game, outfits, race, "executioner/body_1.nif", BipedObjectFlag.Body);
        var hood = Outfit(game, outfits, race, "executioner/hood_1.nif", BipedObjectFlag.Hair);
        var boots = Outfit(game, outfits, race, "executioner/boots_1.nif", BipedObjectFlag.Feet);
        var guard = Outfit(game, outfits, race, "guard/cuirassf_1.nif", BipedObjectFlag.Body);
        var barbarian = Outfit(game, outfits, race, "barbarian/torsof_1.nif", BipedObjectFlag.Body);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        var coverage = new SessionCoverage(session);
        double Share(Armor armor, BodyRegion region) => Covered.Share(coverage, SkyrimMo2.Armor(session, armor.FormKey), region);

        Covered.Skin(coverage, SkyrimMo2.Armor(session, executioner.FormKey), BodyRegion.Chest).ShouldBe(1);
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

    private static TheoryData<string, string> Matrix(string[] bodies, string[] skeletons)
    {
        var data = new TheoryData<string, string>();
        foreach (var body in bodies)
        {
            foreach (var skeleton in skeletons)
            {
                data.Add(body, skeleton);
            }
        }
        return data;
    }

    // a race whose women wear the given body on the given skeleton
    private static Race Race(SkyrimMo2 game, string body, string skeleton)
    {
        game.Files("Bodies", $"meshes/actors/character/character assets/femalebody_1.nif", TestAssets.Read($"skyrimse/bodies/{body}/femalebody_1.nif"));
        game.Files("Skeleton", $"meshes/actors/character/character assets/skeleton_female.nif", TestAssets.Read($"skyrimse/skeletons/{skeleton}/skeleton_female.nif"));
        var race = game.Master.Races.AddNew("TestRace");
        race.SkeletalModel = new GenderedItem<SimpleModel?>(null, new SimpleModel { File = Assets + "skeleton_female.nif" });
        var naked = game.Master.ArmorAddons.AddNew("NakedTorso");
        naked.Race.SetTo(race);
        naked.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
        naked.WorldModel = new GenderedItem<Model?>(null, new Model { File = Assets + "femalebody_1.nif" });
        var skin = game.Master.Armors.AddNew("SkinNaked");
        skin.Race.SetTo(race);
        skin.Armature.Add(naked);
        race.Skin.SetTo(skin);
        return race;
    }

    // an armor of one addon, its mesh copied from the vendored outfits
    private static Armor Outfit(SkyrimMo2 game, SkyrimMod mod, Race race, string mesh, BipedObjectFlag slots)
    {
        game.Files("Meshes", $"meshes/test/{mesh}", TestAssets.Read($"skyrimse/outfits/{mesh}"));
        var name = mesh.Replace('/', '_').Replace(".nif", "", StringComparison.Ordinal);
        var addon = mod.ArmorAddons.AddNew(name + "AA");
        addon.Race.SetTo(race);
        addon.BodyTemplate = new BodyTemplate { FirstPersonFlags = slots };
        addon.WorldModel = new GenderedItem<Model?>(null, new Model { File = @"test\" + mesh.Replace('/', '\\') });
        var armor = mod.Armors.AddNew(name);
        armor.Race.SetTo(race);
        armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = slots };
        armor.Armature.Add(addon);
        return armor;
    }
}
