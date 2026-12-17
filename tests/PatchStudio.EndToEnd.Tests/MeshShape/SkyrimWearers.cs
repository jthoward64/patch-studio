// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace PatchStudio.EndToEnd.Tests.MeshShape;

/// <summary>Skyrim wearers of vendored bodies and skeletons, and armors of vendored outfit meshes, in an MO2 modlist.</summary>
internal static class SkyrimWearers
{
    private const string Assets = @"actors\character\character assets\";

    /// <summary>A race whose women wear the vendored body on the vendored skeleton, both as loose files in mods of their own; at the key given, or a new form.</summary>
    public static Race Race(SkyrimMo2 game, string body, string skeleton, FormKey? key = null)
    {
        game.Files("Bodies", $"meshes/actors/character/character assets/femalebody_1.nif", TestAssets.Read($"skyrimse/bodies/{body}/femalebody_1.nif"));
        game.Files("Skeleton", $"meshes/actors/character/character assets/skeleton_female.nif", TestAssets.Read($"skyrimse/skeletons/{skeleton}/skeleton_female.nif"));
        var race = key is { } at ? game.Master.Races.AddNew(at) : game.Master.Races.AddNew();
        race.EditorID = "TestRace";
        race.Flags = Mutagen.Bethesda.Skyrim.Race.Flag.Playable;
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

    /// <summary>An armor of one addon for the race, its mesh copied from the vendored outfits.</summary>
    public static Armor Outfit(SkyrimMo2 game, SkyrimMod mod, Race race, string mesh, BipedObjectFlag slots)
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
