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

namespace PatchStudio.EndToEnd.Tests.MeshShape;

/// <summary>A Fallout 4 game folder of vendored bodies, skeletons and outfits, its meshes in plugin-named archives.</summary>
internal static class Fallout4Wearers
{
    private const string Assets = @"Actors\Character\CharacterAssets\";

    /// <summary>A halter bikini, a crop top with skirt and stockings, and leggings, in the order <c>Open</c> returns their armors.</summary>
    public static readonly string[] Meshes = ["bathingsuit/BathingSuit01.nif", "highschool/FOutfit.nif", "leggings/leggings.nif"];

    // a game folder whose meshes all sit in plugin-named archives, as the game ships them
    public static (ProjectSession Session, IReadOnlyList<FormKey> Armors) Open(TempTree tree, string body, string skeleton, params string[] keywords) =>
        Open(tree, body, skeleton, new Fallout4WearerOptions(), keywords);

    // as above, the race playable or not, and each outfit altered, given the master's keywords by editor ID
    public static (ProjectSession Session, IReadOnlyList<FormKey> Armors) Open(TempTree tree, string body, string skeleton, Fallout4WearerOptions options, params string[] keywords)
    {
        tree.Dir("game/Data");
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var keywordKeys = keywords.ToDictionary(k => k, k => master.Keywords.AddNew(k).FormKey);
        var race = master.Races.AddNew("TestRace");
        race.Flags = options.Playable ? Race.Flag.Playable : 0;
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
        List<FormKey> armors =
        [
            .. Meshes.Select(mesh => Outfit(outfits, race, mesh, options.Attachments?.GetValueOrDefault(mesh), a => options.Alter?.Invoke(a, k => keywordKeys[k])).FormKey),
        ];
        outfits.WriteToBinary(tree.Path("game/Data/Outfits.esp"));
        TestBa2.Write(tree.Path("game/Data/Outfits - Main.ba2"), [.. Meshes.Select(m => ($"Meshes/test/{m}", TestAssets.Read($"fallout4/outfits/{m}")))]);
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Outfits.esp\n")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), tree.Path("project"), BuiltPatchers.All, options: SessionOptions.Default with { MeshShape = true });
        return (session, armors);
    }

    private static Armor Outfit(Fallout4Mod mod, Race race, string mesh, string? attachment, Action<Armor> alter)
    {
        var name = mesh.Replace('/', '_').Replace(".nif", "", StringComparison.Ordinal);
        var addon = mod.ArmorAddons.AddNew(name + "AA");
        addon.Race.SetTo(race);
        addon.WorldModel = new GenderedItem<Model?>(null, new Model { File = @"test\" + mesh.Replace('/', '\\') });
        var armor = mod.Armors.AddNew(name);
        armor.BipedBodyTemplate = new BipedBodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
        armor.Race.SetTo(race);
        armor.Armatures.Add(Wearing(addon));
        if (attachment is not null)
        {
            var part = new ArmorModification(mod) { EditorID = name + "Part", Model = new Model { File = attachment.Replace('/', '\\') } };
            mod.ObjectModifications.Add(part);
            armor.ObjectTemplates = [new ObjectTemplate<Armor.Property> { Default = true, Includes = [new ObjectTemplateInclude { Mod = part.ToLink<IAObjectModificationGetter>() }] }];
        }
        alter(armor);
        return armor;
    }

    private static ArmorAddonModel Wearing(ArmorAddon addon)
    {
        var model = new ArmorAddonModel();
        model.ArmorAddon.SetTo(addon);
        return model;
    }
}

/// <param name="Playable">Whether the wearers' race is playable.</param>
/// <param name="Alter">Changes each outfit's armor, given a keyword's FormKey by editor ID.</param>
/// <param name="Attachments">An attachment mesh relative to Meshes for outfits by their entry in <see cref="Fallout4Wearers.Meshes"/>, built by the armor's default object template.</param>
internal sealed record Fallout4WearerOptions(bool Playable = true, Action<Armor, Func<string, FormKey>>? Alter = null, IReadOnlyDictionary<string, string>? Attachments = null);
