// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.EndToEnd.Tests.Coverage;

/// <summary>A Fallout 4 game folder of vendored bodies, skeletons and outfits, its meshes in plugin-named archives.</summary>
internal static class Fallout4Wearers
{
    private const string Assets = @"Actors\Character\CharacterAssets\";

    /// <summary>A halter bikini, a crop top with skirt and stockings, and leggings, in the order <c>Open</c> returns their armors.</summary>
    public static readonly string[] Meshes = ["bathingsuit/BathingSuit01.nif", "highschool/FOutfit.nif", "leggings/leggings.nif"];

    // a game folder whose meshes all sit in plugin-named archives, as the game ships them
    public static (ProjectSession Session, IReadOnlyList<FormKey> Armors) Open(TempTree tree, string body, string skeleton, params string[] keywords) =>
        Open(tree, body, skeleton, null, keywords);

    // as above, each outfit taking the biped slots given for it, in the order of Meshes
    public static (ProjectSession Session, IReadOnlyList<FormKey> Armors) Open(TempTree tree, string body, string skeleton, BipedObjectFlag[]? slots, params string[] keywords)
    {
        tree.Dir("game/Data");
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        foreach (var keyword in keywords)
        {
            master.Keywords.AddNew(keyword);
        }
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
        List<FormKey> armors = [.. Meshes.Select((mesh, i) => Outfit(outfits, race, mesh, slots?[i]).FormKey)];
        outfits.WriteToBinary(tree.Path("game/Data/Outfits.esp"));
        TestBa2.Write(tree.Path("game/Data/Outfits - Main.ba2"), [.. Meshes.Select(m => ($"Meshes/test/{m}", TestAssets.Read($"fallout4/outfits/{m}")))]);
        var modlist = Modlist.Discovered("Test", new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Outfits.esp\n")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), BuiltPatchers.All);
        return (session, armors);
    }

    private static Armor Outfit(Fallout4Mod mod, Race race, string mesh, BipedObjectFlag? slots)
    {
        var name = mesh.Replace('/', '_').Replace(".nif", "", StringComparison.Ordinal);
        var addon = mod.ArmorAddons.AddNew(name + "AA");
        addon.Race.SetTo(race);
        addon.WorldModel = new GenderedItem<Model?>(null, new Model { File = @"test\" + mesh.Replace('/', '\\') });
        var armor = mod.Armors.AddNew(name);
        armor.Race.SetTo(race);
        armor.Armatures.Add(Wearing(addon));
        if (slots is { } flags)
        {
            armor.BipedBodyTemplate = new BipedBodyTemplate { FirstPersonFlags = flags };
        }
        return armor;
    }

    private static ArmorAddonModel Wearing(ArmorAddon addon)
    {
        var model = new ArmorAddonModel();
        model.ArmorAddon.SetTo(addon);
        return model;
    }
}
