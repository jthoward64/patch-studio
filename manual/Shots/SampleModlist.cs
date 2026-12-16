// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Tests.Support;

namespace PatchStudio.Manual.Shots;

/// <summary>A made-up Skyrim modlist: one mod's leather outfit, with meshes and textures.</summary>
internal sealed class SampleModlist : IDisposable
{
    public const string Tunic = "Leather Tunic";

    private const string Mod = "Leather Outfit";
    private const string Skeleton = @"Actors\Character\Character Assets Female\skeleton_female.nif";

    private readonly SkyrimMo2 _game = new("ArmorLight", "ArmorCuirass", "ArmorHelmet", "ArmorBoots", "ArmorGauntlets");

    /// <summary>A file of the app's settings for this modlist.</summary>
    public string Settings(string name) => Path.Combine(_game.Tree.Dir("settings"), name);

    public Modlist Write()
    {
        // the race the app previews armor on
        var nord = new Race(FormKey.Factory("013746:Skyrim.esm"), SkyrimRelease.SkyrimSE)
        {
            EditorID = "NordRace",
            Name = "Nord",
            Flags = Race.Flag.Playable,
            SkeletalModel = new GenderedItem<SimpleModel?>(null, new SimpleModel { File = Skeleton }),
        };
        _game.Master.Races.Add(nord);
        _game.Files(Mod, "Meshes/" + Skeleton.Replace('\\', '/'), Mesh("skeleton_female"));

        var mod = _game.Mod(Mod);
        foreach (var (id, name, weight, value, rating, keyword, slot, mesh, texture) in new[]
        {
            ("LeatherTunic", Tunic, 6f, 125u, 26f, "ArmorCuirass", 32, "body_1", "torso"),
            ("LeatherHood", "Leather Hood", 2f, 60u, 12f, "ArmorHelmet", 31, "hood_1", "cap"),
            ("LeatherGloves", "Leather Gloves", 2f, 25u, 7f, "ArmorGauntlets", 33, "gloves_1", "gloves"),
            ("LeatherBoots", "Leather Boots", 2f, 25u, 7f, "ArmorBoots", 37, "boots_1", "boots"),
        })
        {
            var body = new BodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([slot]), ArmorType = ArmorType.LightArmor };
            var addon = mod.ArmorAddons.AddNew(id + "AA");
            addon.Race = nord.ToNullableLink();
            addon.BodyTemplate = body.DeepCopy();
            addon.WorldModel = new GenderedItem<Model?>(null, new Model { File = $@"Armor\LeatherOutfit\{mesh}.nif" });
            var armor = mod.Armors.AddNew(id);
            (armor.Name, armor.Weight, armor.Value, armor.ArmorRating, armor.BodyTemplate) = (name, weight, value, rating, body);
            armor.Race = nord.ToNullableLink();
            armor.Keywords = [new FormLink<IKeywordGetter>(_game.Keyword("ArmorLight")), new FormLink<IKeywordGetter>(_game.Keyword(keyword))];
            armor.Armature.Add(addon);
            _game.Files(Mod, $"Meshes/Armor/LeatherOutfit/{mesh}.nif", Mesh(mesh));
            _game.Files(Mod, $"Textures/Clothes/Executioner/Executioners_{texture}.dds", Leather.Dds(256));
        }
        return _game.Write();
    }

    public void Dispose() => _game.Dispose();

    private static byte[] Mesh(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "meshes", name + ".nif"));
}
