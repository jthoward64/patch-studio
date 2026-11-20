// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Assets;
using Shouldly;

namespace PatchStudio.Core.Tests.Assets;

public sealed class ModelFilesTests
{
    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
    private readonly Dictionary<FormKey, IMajorRecordGetter> _records = [];

    [Fact]
    public void AWearerGetsOnlyItsRacesAddonsOnItsSkeleton()
    {
        var nord = Race("NordRace", "Actors/Character/skeleton.nif");
        var horse = Race("HorseRace", "Actors/Horse/skeleton.nif");
        var skin = Armor(Addon("NakedTorso", nord, BipedObjectFlag.Body, "body.nif"), Addon("NakedHorse", horse, BipedObjectFlag.Body, "horse.nif"));

        var files = ModelFiles.Of(skin, Resolve, nord.FormKey);

        files.Select(f => (f.Path, f.Skeleton, f.Sex)).ShouldBe([
            ("Meshes/male/body.nif", "Meshes/Actors/Character/skeleton.nif", MaleFemaleGender.Male),
            ("Meshes/female/body.nif", "Meshes/Actors/Character/skeleton_female.nif", MaleFemaleGender.Female),
        ]);
    }

    [Fact]
    public void AddonsInCoveredSlotsAreLeftOut()
    {
        var nord = Race("NordRace", "Actors/Character/skeleton.nif");
        var skin = Armor(Addon("NakedTorso", nord, BipedObjectFlag.Body, "body.nif"), Addon("NakedHands", nord, BipedObjectFlag.Hands, "hands.nif"));

        var files = ModelFiles.Of(skin, Resolve, nord.FormKey, (uint)BipedObjectFlag.Body);

        files.Select(f => f.Path).ShouldBe(["Meshes/male/hands.nif", "Meshes/female/hands.nif"]);
    }

    [Theory]
    [InlineData(MaleFemaleGender.Male)]
    [InlineData(MaleFemaleGender.Female)]
    public void TheWearersMeshesComeFirstForEachSexWithEveryOtherStillListed(MaleFemaleGender sex)
    {
        var nord = Race("NordRace", "Actors/Character/skeleton.nif");
        var orc = Race("OrcRace", "Actors/Character/skeleton.nif");
        var wig = Armor(Addon("HelmetOrc", orc, BipedObjectFlag.Hair, "helmetorc.nif"), Addon("Wig", nord, BipedObjectFlag.Hair, "wig.nif"));

        var files = ModelFiles.WornFirst(wig, Resolve, nord.FormKey);

        files.First(f => f.Sex == sex).Addon.ShouldBe("Wig");
        files.Select(f => (f.Addon, f.Worn)).ShouldBe([("Wig", true), ("Wig", true), ("HelmetOrc", false), ("HelmetOrc", false)]);
    }

    [Fact]
    public void WithoutAWearerEveryAddonAndTheGroundModelAreListed()
    {
        var nord = Race("NordRace", "Actors/Character/skeleton.nif");
        var horse = Race("HorseRace", "Actors/Horse/skeleton.nif");
        var armor = Armor(Addon("Torso", nord, BipedObjectFlag.Body, "body.nif"), Addon("Horse", horse, BipedObjectFlag.Body, "horse.nif"));
        armor.WorldModel = new GenderedItem<ArmorModel?>(new ArmorModel { Model = new Model { File = "ground.nif" } }, null);

        ModelFiles.Of(armor, Resolve).Select(f => (f.Path, f.Sex)).ShouldBe([
            ("Meshes/male/body.nif", MaleFemaleGender.Male),
            ("Meshes/female/body.nif", MaleFemaleGender.Female),
            ("Meshes/male/horse.nif", MaleFemaleGender.Male),
            ("Meshes/female/horse.nif", MaleFemaleGender.Female),
            ("Meshes/ground.nif", null),
        ]);
    }

    private IMajorRecordGetter? Resolve(FormKey key) => _records.GetValueOrDefault(key);

    private Race Race(string editorId, string skeleton)
    {
        var race = _mod.Races.AddNew(editorId);
        race.SkeletalModel = new GenderedItem<SimpleModel?>(new SimpleModel { File = skeleton }, new SimpleModel { File = skeleton.Replace("skeleton", "skeleton_female", StringComparison.Ordinal) });
        _records[race.FormKey] = race;
        return race;
    }

    private ArmorAddon Addon(string editorId, Race race, BipedObjectFlag slots, string file)
    {
        var addon = _mod.ArmorAddons.AddNew(editorId);
        addon.Race.SetTo(race);
        addon.BodyTemplate = new BodyTemplate { FirstPersonFlags = slots };
        addon.WorldModel = new GenderedItem<Model?>(new Model { File = "male/" + file }, new Model { File = "female/" + file });
        _records[addon.FormKey] = addon;
        return addon;
    }

    private Armor Armor(params ArmorAddon[] addons)
    {
        var armor = _mod.Armors.AddNew("Armor");
        foreach (var addon in addons)
        {
            armor.Armature.Add(addon);
        }
        _records[armor.FormKey] = armor;
        return armor;
    }
}
