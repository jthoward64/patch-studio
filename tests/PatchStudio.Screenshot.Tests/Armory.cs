// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Screenshot.Tests;

internal static class Armory
{
    /// <summary>Four vanilla-like pieces in one mod, heavy or light, each with its slot's keyword and slot.</summary>
    public static SkyrimMo2 Write()
    {
        var game = new SkyrimMo2("ArmorHeavy", "ArmorLight", "ArmorCuirass", "ArmorHelmet", "ArmorBoots", "ArmorGauntlets");
        var armory = game.Mod("Armory");
        foreach (var (id, name, weight, kind, piece, slot) in new[]
        {
            ("SteelPlate", "Steel Plate Armor", 38f, "ArmorHeavy", "ArmorCuirass", 32),
            ("SteelHelmet", "Steel Plate Helmet", 5f, "ArmorHeavy", "ArmorHelmet", 31),
            ("LeatherBoots", "Leather Boots", 2f, "ArmorLight", "ArmorBoots", 37),
            ("ElvenGauntlets", "Elven Gauntlets", 1f, "ArmorLight", "ArmorGauntlets", 33),
        })
        {
            var armor = armory.Armors.AddNew(id);
            (armor.Name, armor.Weight) = (name, weight);
            armor.Keywords = [new FormLink<IKeywordGetter>(game.Keyword(kind)), new FormLink<IKeywordGetter>(game.Keyword(piece))];
            armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = (BipedObjectFlag)Contract.BipedSlotFlags.Of([slot]) };
        }
        return game;
    }
}
