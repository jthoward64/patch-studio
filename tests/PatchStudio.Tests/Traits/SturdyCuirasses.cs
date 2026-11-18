// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Tests.Traits;

/// <summary>
/// Heavy cuirasses of rating 50, with vanilla's keywords and Outfit Recognition Framework's Sturdy loaded: vanilla guesses Heavy, Armor Cuirass
/// and Armor, and outfit keywords suggests Sturdy once Heavy and Armor Cuirass are on it.
/// </summary>
internal static class SturdyCuirasses
{
    /// <summary>The Traits a cuirass has once every suggestion is accepted.</summary>
    public static readonly IReadOnlyList<string> Accepted = ["outfit:ORF_Sturdy", "vanilla:ArmorCuirass", "vanilla:ArmorHeavy", "vanilla:VendorItemArmor"];

    /// <returns>The cuirasses, in the order named.</returns>
    public static IReadOnlyList<FormKey> Add(SkyrimMo2 game, params string[] names)
    {
        foreach (var (id, name) in new[] { (0x6BBD2u, "ArmorHeavy"), (0x6C0ECu, "ArmorCuirass"), (0x8F959u, "VendorItemArmor") })
        {
            game.Master.Keywords.Add(new Keyword(new FormKey(game.Master.ModKey, id), SkyrimRelease.SkyrimSE) { EditorID = name });
        }
        var orf = game.Plugin(ModKey.FromFileName("Outfit Recognition Framework.esp"));
        orf.Keywords.Add(new Keyword(new FormKey(orf.ModKey, 0x817), SkyrimRelease.SkyrimSE) { EditorID = "ORF_Sturdy" });
        var armory = game.Mod("Armory");
        List<FormKey> cuirasses = [];
        foreach (var name in names)
        {
            var cuirass = armory.Armors.AddNew();
            (cuirass.Name, cuirass.ArmorRating) = (name, 50);
            cuirass.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.HeavyArmor, FirstPersonFlags = BipedObjectFlag.Body };
            cuirasses.Add(cuirass.FormKey);
        }
        return cuirasses;
    }
}
