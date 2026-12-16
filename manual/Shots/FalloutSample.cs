// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Manual.Shots;

/// <summary>Fallout 4 with two made-up mods: caravan gear that looks like the game's own, and a rebalance of both.</summary>
internal static class FalloutSample
{
    public const string Outfit = "Caravan Scout Outfit";
    public const string Rifle = "Caravan Rifle";

    public static SampleGame Create(IReadOnlyList<LinkedMod> mods)
    {
        var game = new SampleGame(
            "Fallout 4", "fallout4", "Fallout4",
            "Fallout4.esm", "DLCRobot.esm", "DLCworkshop0?.esm", "DLCCoast.esm", "DLCNukaWorld.esm", "Fallout4 - *.ba2", "DLC* - *.ba2");
        foreach (var mod in mods)
        {
            game.Link(mod);
        }
        using var fallout = Fallout4Mod.CreateFromBinaryOverlay(Path.Combine(game.Data, "Fallout4.esm"), Fallout4Release.Fallout4);

        var caravan = Plugin(game, "Caravan Outfitters");
        var outfit = Armor(caravan, fallout, "ClothesMinutemanOutfit", "CaravanScoutOutfit", Outfit, 2.5f, 35);
        // as in many mods, not every piece has all of its keywords
        outfit.Keywords!.Clear();
        Armor(caravan, fallout, "ClothesMinutemanHat", "CaravanScoutHat", "Caravan Scout Hat", 0.4f, 20);
        Armor(caravan, fallout, "ClothesGenericJumpsuit", "CaravanHandCoveralls", "Caravan Hand Coveralls", 2, 18);
        Armor(caravan, fallout, "Armor_Leather_Torso", "CaravanChestPiece", "Caravan Chest Piece", 6, 45);
        var rifle = caravan.Weapons.DuplicateInAsNewRecord(fallout.Weapons.Single(w => w.EditorID == "HuntingRifle"), "CaravanRifle");
        (rifle.EditorID, rifle.Name, rifle.Weight, rifle.Value, rifle.BaseDamage) = ("CaravanRifle", Rifle, 8, 75, 40);
        var cola = caravan.Ingestibles.DuplicateInAsNewRecord(fallout.Ingestibles.Single(i => i.EditorID == "NukaCola"), "CaravanCola");
        (cola.EditorID, cola.Name, cola.Value) = ("CaravanCola", "Caravan Cola", 12);

        var balance = Plugin(game, "Balanced Wasteland");
        foreach (var (id, weight, value) in new[] { ("Armor_Leather_Torso", 6f, 30), ("Armor_Metal_Torso", 10f, 55), ("Armor_Combat_Torso", 9f, 90) })
        {
            var armor = balance.Armors.GetOrAddAsOverride(fallout.Armors.Single(a => a.EditorID == id));
            (armor.Weight, armor.Value) = (weight, value);
        }
        var lighter = balance.Weapons.GetOrAddAsOverride(rifle);
        (lighter.Weight, lighter.BaseDamage) = (7, 42);
        return game;
    }

    private static Fallout4Mod Plugin(SampleGame game, string name)
    {
        var plugin = new Fallout4Mod(ModKey.FromFileName(name + ".esp"), Fallout4Release.Fallout4);
        game.Add(plugin);
        return plugin;
    }

    // one of the game's armors under another name
    private static Armor Armor(Fallout4Mod mod, IFallout4ModGetter fallout, string like, string id, string name, float weight, int value)
    {
        var armor = mod.Armors.DuplicateInAsNewRecord(fallout.Armors.Single(a => a.EditorID == like), id);
        (armor.EditorID, armor.Name, armor.Weight, armor.Value) = (id, name, weight, value);
        return armor;
    }
}
