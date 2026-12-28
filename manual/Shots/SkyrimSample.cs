// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;

namespace PatchStudio.Manual.Shots;

/// <summary>Skyrim with three made-up mods: an outfit, guards' gear and a rebalance of both and the game's own.</summary>
internal static class SkyrimSample
{
    public const string Boots = "Hunter's Boots";
    public const string Tunic = "Hunter's Tunic";
    public const string Hood = "Hunter's Hood";
    public const string Cuirass = "Northern Guard's Cuirass";

    private const string Wardrobe = "Hunter's Wardrobe";
    private const string Guard = "Northern Guard";

    private static readonly string[] Presets = ["Athletic", "Slim"];

    public static SampleGame Create(IReadOnlyList<LinkedMod> mods)
    {
        var game = new SampleGame(
            "Skyrim Special Edition", "skyrimse", "Skyrim",
            "Skyrim.esm", "Update.esm", "Dawnguard.esm", "HearthFires.esm", "Dragonborn.esm", "Skyrim - *.bsa");
        foreach (var mod in mods)
        {
            game.Link(mod);
        }
        using var skyrim = SkyrimMod.CreateFromBinaryOverlay(Path.Combine(game.Data, "Skyrim.esm"), SkyrimRelease.SkyrimSE);
        // the outfits' meshes hang from bones the game's own skeleton lacks
        game.Put("Skeleton", "Meshes/Actors/Character/Character Assets Female/skeleton_female.nif", Mesh("skeleton_female"));

        // as in many mods, not every piece has all of its keywords
        var wardrobe = Plugin(game, Wardrobe);
        Armor(game, wardrobe, skyrim, "HunterTunic", Tunic, ArmorType.LightArmor, 5, 140, 24, 32, "body_1", "ArmorLight", "ArmorCuirass");
        Armor(game, wardrobe, skyrim, "HunterHood", Hood, ArmorType.LightArmor, 1.5f, 65, 11, 31, "hood_1", "ArmorLight", "ArmorHelmet", "ArmorMaterialLeather", "VendorItemArmor");
        Armor(game, wardrobe, skyrim, "HunterGloves", "Hunter's Gloves", ArmorType.LightArmor, 1.5f, 30, 6, 33, "gloves_1", "ArmorLight", "ArmorGauntlets", "ArmorMaterialLeather", "VendorItemArmor");
        Armor(game, wardrobe, skyrim, "HunterBoots", Boots, ArmorType.LightArmor, 1.5f, 30, 6, 37, "boots_1", "ArmorLight", "VendorItemArmor");
        Weapon(wardrobe, skyrim, "HuntingBow", "HunterBow", "Hunter's Bow", 8, 85);

        var guard = Plugin(game, Guard);
        var cuirass = Armor(game, guard, skyrim, "NorthernGuardCuirass", "Northern Guard Cuirass", ArmorType.LightArmor, 14, 180, 27, 32, "cuirassf_1", "ArmorLight", "ArmorCuirass", "VendorItemArmor");
        Armor(game, guard, skyrim, "NorthernGuardPlate", "Fur-Lined Steel Armor", ArmorType.HeavyArmor, 32, 310, 33, 32, "torsof_1", "ArmorHeavy", "ArmorMaterialSteel");
        Weapon(guard, skyrim, "SteelSword", "NorthernGuardSword", "Northern Guard Sword", 9, 70);
        Weapon(guard, skyrim, "SteelDagger", "NorthernGuardDagger", "Northern Guard Dagger", 6, 35);
        // the one texture of these meshes that is not the game's
        game.Put(Guard, "Textures/Armor/BarbarianSteel/top.dds", Leather.Dds(256));

        var balance = Plugin(game, "Balanced Gear");
        foreach (var (id, weight, value, rating) in new[]
        {
            ("ArmorIronCuirass", 26f, 110u, 27f), ("ArmorSteelCuirassA", 30f, 290u, 34f), ("ArmorEbonyCuirass", 34f, 1800u, 46f),
            ("ArmorHideCuirass", 4f, 45u, 19f), ("ArmorLeatherCuirass", 5f, 130u, 25f), ("ArmorGlassCuirass", 8f, 1100u, 39f),
        })
        {
            var armor = balance.Armors.GetOrAddAsOverride(skyrim.Armors.Single(a => a.EditorID == id));
            (armor.Weight, armor.Value, armor.ArmorRating) = (weight, value, rating);
        }
        var heavier = balance.Armors.GetOrAddAsOverride(cuirass);
        (heavier.Name, heavier.Weight, heavier.Value, heavier.ArmorRating) = (Cuirass, 11, 210, 28);
        foreach (var (id, damage) in new[] { ("IronSword", (ushort)8), ("SteelSword", (ushort)9), ("ElvenSword", (ushort)13) })
        {
            balance.Weapons.GetOrAddAsOverride(skyrim.Weapons.Single(w => w.EditorID == id)).BasicStats!.Damage = damage;
        }
        return game;
    }

    /// <summary>As <see cref="Create"/>, the outfits with BodySlide projects.</summary>
    public static SampleGame WithBodySlide(IReadOnlyList<LinkedMod> mods)
    {
        const string Tool = "CalienteTools/BodySlide";
        var game = Create(mods);
        void Text(string mod, string path, string content) => game.Put(mod, $"{Tool}/{path}", System.Text.Encoding.UTF8.GetBytes(content));
        void Sets(string mod, params IReadOnlyList<(string Name, string Mesh)> outfits)
        {
            Text(mod, $"SliderSets/{mod}.osp", $"""
                <SliderSetInfo version="1">{string.Concat(outfits.Select(o => $"""
                <SliderSet name="{o.Name}"><DataFolder>{mod}</DataFolder><SourceFile>{o.Mesh}_1.nif</SourceFile><OutputPath>meshes\armor\{mod}</OutputPath><OutputFile GenWeights="true">{o.Mesh}</OutputFile><Shape target="S">S</Shape></SliderSet>
                """))}</SliderSetInfo>
                """);
            Text(mod, $"SliderGroups/{mod}.xml", $"""<SliderGroups><Group name="{mod}">{string.Concat(outfits.Select(o => $"""<Member name="{o.Name}"/>"""))}</Group></SliderGroups>""");
            foreach (var mesh in outfits.Select(o => o.Mesh).Distinct())
            {
                game.Put(mod, $"{Tool}/ShapeData/{mod}/{mesh}_1.nif", Mesh(mesh == "cuirassf" ? "cuirassf_1" : $"{mesh}_1"));
            }
        }
        Sets(Wardrobe, (Tunic, "body"), (Tunic + " (Short)", "body"), (Hood, "hood"), ("Hunter's Gloves", "gloves"), (Boots, "boots"));
        Sets(Guard, (Cuirass, "cuirassf"), ("Fur-Lined Steel Armor", "torsof"));
        Text(Wardrobe, "SliderPresets/Presets.xml", $"""
            <SliderPresets>{string.Concat(Presets.Select(p => $"""<Preset name="{p}"><Group name="{Wardrobe}"/><Group name="{Guard}"/></Preset>"""))}</SliderPresets>
            """);
        return game;
    }

    private static SkyrimMod Plugin(SampleGame game, string name)
    {
        var plugin = new SkyrimMod(ModKey.FromFileName(name + ".esp"), SkyrimRelease.SkyrimSE);
        game.Add(plugin);
        return plugin;
    }

    private static Armor Armor(SampleGame game, SkyrimMod mod, ISkyrimModGetter skyrim, string id, string name, ArmorType type, float weight, uint value, float rating, int slot, string mesh, params IReadOnlyList<string> keywords)
    {
        var nord = skyrim.Races.Single(r => r.EditorID == "NordRace");
        var body = new BodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([slot]), ArmorType = type };
        var addon = mod.ArmorAddons.AddNew(id + "AA");
        addon.Race = nord.ToNullableLink();
        addon.BodyTemplate = body.DeepCopy();
        addon.WorldModel = new GenderedItem<Model?>(null, new Model { File = $@"Armor\{mod.ModKey.Name}\{mesh}.nif" });
        var armor = mod.Armors.AddNew(id);
        (armor.Name, armor.Weight, armor.Value, armor.ArmorRating, armor.BodyTemplate) = (name, weight, value, rating, body);
        armor.Race = nord.ToNullableLink();
        armor.Keywords = [.. keywords.Select(k => skyrim.Keywords.Single(r => r.EditorID == k).ToLink())];
        armor.Armature.Add(addon);
        game.Put(mod.ModKey.Name, $"Meshes/Armor/{mod.ModKey.Name}/{mesh}.nif", Mesh(mesh));
        return armor;
    }

    // one of the game's weapons under another name
    private static void Weapon(SkyrimMod mod, ISkyrimModGetter skyrim, string like, string id, string name, ushort damage, uint value)
    {
        var weapon = mod.Weapons.DuplicateInAsNewRecord(skyrim.Weapons.Single(w => w.EditorID == like), id);
        (weapon.EditorID, weapon.Name) = (id, name);
        (weapon.BasicStats!.Damage, weapon.BasicStats.Value) = (damage, value);
    }

    private static byte[] Mesh(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "meshes", name + ".nif"));
}
