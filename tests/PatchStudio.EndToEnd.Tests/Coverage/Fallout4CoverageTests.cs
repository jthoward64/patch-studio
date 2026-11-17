// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Coverage;
using PatchStudio.Core.Coverage;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.Coverage;

public sealed class Fallout4CoverageTests
{
    private const string Assets = @"Actors\Character\CharacterAssets\";

    public static TheoryData<string, string> Wearers { get; } = WearerMatrix.Of(["cbbe", "fusiongirl"], ["skeletal-adjustments", "zex"]);

    // a bikini bottom, a crop top with skirt and stockings, and leggings, in that order
    private static readonly string[] Meshes = ["bathingsuit/BathingSuit01.nif", "highschool/FOutfit.nif", "leggings/leggings.nif"];

    [Theory]
    [MemberData(nameof(Wearers))]
    public void OutfitsInArchivesCoverWhatTheyShouldOnEveryBodyAndSkeleton(string body, string skeleton)
    {
        using var tree = new TempTree();
        var (session, armors) = Open(tree, body, skeleton);
        var coverage = new SessionCoverage(session);
        var highschool = ListedArmor.Of(session, armors[1]);
        double Share(int outfit, BodyRegion region) => Covered.Share(coverage, ListedArmor.Of(session, armors[outfit]), region);

        Covered.Skin(coverage, highschool, BodyRegion.Chest).ShouldBe(1);
        Share(1, BodyRegion.Chest).ShouldBe(1);
        Share(1, BodyRegion.Waist).ShouldBe(1);
        Share(1, BodyRegion.LeftCalf).ShouldBe(1);
        Share(1, BodyRegion.Belly).ShouldBe(0);
        Share(1, BodyRegion.LeftUpperArm).ShouldBe(0);
        Share(2, BodyRegion.LeftThigh).ShouldBe(1);
        Share(2, BodyRegion.RightCalf).ShouldBe(1);
        Share(2, BodyRegion.Chest).ShouldBe(0);
        Share(0, BodyRegion.Pelvis).ShouldBeGreaterThan(0.5);
        Share(0, BodyRegion.Chest).ShouldBe(0);
        Share(0, BodyRegion.LeftThigh).ShouldBe(0);
        Covered.Reaches(coverage, highschool, BodyRegion.LeftBreast).ShouldBe(skeleton == "zex");
    }

    [Fact]
    public void BreastsAndVulvaAreCheckedOnASkeletonWithTheirBones()
    {
        using var tree = new TempTree();
        var (session, armors) = Open(tree, "cbbe", "zex");
        var coverage = new SessionCoverage(session);

        Covered.Share(coverage, ListedArmor.Of(session, armors[1]), BodyRegion.LeftBreast).ShouldBe(1);
        Covered.Share(coverage, ListedArmor.Of(session, armors[0]), BodyRegion.LeftBreast).ShouldBe(0);
        Covered.Share(coverage, ListedArmor.Of(session, armors[0]), BodyRegion.Vulva).ShouldBe(1);
    }

    // a game folder whose meshes all sit in plugin-named archives, as the game ships them
    private static (ProjectSession Session, IReadOnlyList<FormKey> Armors) Open(TempTree tree, string body, string skeleton)
    {
        tree.Dir("game/Data");
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var race = master.Races.AddNew("TestRace");
        race.SkeletalModel = new GenderedItem<SimpleModel?>(null, new SimpleModel { File = Assets + "skeleton.nif" });
        var naked = master.ArmorAddons.AddNew("NakedTorso");
        naked.Race.SetTo(race);
        naked.WorldModel = new GenderedItem<Model?>(null, new Model { File = Assets + "FemaleBody.nif" });
        var skin = master.Armors.AddNew("SkinNaked");
        skin.Race.SetTo(race);
        skin.Armatures.Add(Wearing(naked));
        race.Skin.SetTo(skin);
        master.WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        TestBa2.Write(tree.Path("game/Data/Fallout4 - Meshes.ba2"),
        [
            ("Meshes/" + (Assets + "FemaleBody.nif").Replace('\\', '/'), TestAssets.Read($"fallout4/bodies/{body}/FemaleBody.nif")),
            ("Meshes/" + (Assets + "skeleton.nif").Replace('\\', '/'), TestAssets.Read($"fallout4/skeletons/{skeleton}/skeleton.nif")),
        ]);
        var outfits = new Fallout4Mod(ModKey.FromFileName("Outfits.esp"), Fallout4Release.Fallout4);
        List<FormKey> armors = [.. Meshes.Select(mesh => Outfit(outfits, race, mesh).FormKey)];
        outfits.WriteToBinary(tree.Path("game/Data/Outfits.esp"));
        TestBa2.Write(tree.Path("game/Data/Outfits - Main.ba2"), [.. Meshes.Select(m => ($"Meshes/test/{m}", TestAssets.Read($"fallout4/outfits/{m}")))]);
        var modlist = Modlist.Discovered("Test", new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Outfits.esp\n")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), BuiltPatchers.All);
        return (session, armors);
    }

    private static Armor Outfit(Fallout4Mod mod, Race race, string mesh)
    {
        var name = mesh.Replace('/', '_').Replace(".nif", "", StringComparison.Ordinal);
        var addon = mod.ArmorAddons.AddNew(name + "AA");
        addon.Race.SetTo(race);
        addon.WorldModel = new GenderedItem<Model?>(null, new Model { File = @"test\" + mesh.Replace('/', '\\') });
        var armor = mod.Armors.AddNew(name);
        armor.Race.SetTo(race);
        armor.Armatures.Add(Wearing(addon));
        return armor;
    }

    private static ArmorAddonModel Wearing(ArmorAddon addon)
    {
        var model = new ArmorAddonModel();
        model.ArmorAddon.SetTo(addon);
        return model;
    }
}
