// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.KeywordPacks;

/// <summary>
/// Eating Animations and Sounds' foods, which its KID files create: its script plays a food's animation on an item carrying <c>EASKID_All</c>,
/// the food's group keyword and the food's keyword, and only the first food it finds.
/// </summary>
internal static class EatingAnimations
{
    private const string Name = "Eating Animations and Sounds";

    private const string Prefix = "EASkey_";

    // by group, EASKID_Group01 first
    private static readonly string[][] Groups =
    [
        ["Ale", "AltoWine01", "AltoWine02", "AppleCabbageStew", "ArgonianBloodWine", "AshHopperLeg", "AshHopperMeat", "AshYam", "BakedPotatoes", "BeefStew"],
        ["BlackBriarMead", "BlackBriarMeadPrivateReserve", "BoarMeat", "BoiledCremeTreat", "BraidedBread", "Bread", "BreadHalf", "Butter", "Cabbage",
            "CabbagePotatoSoup"],
        ["CabbageSoup", "Carrot", "CharredSkeeverMeat", "ChickenBreast", "ClamChowder", "ClamMeat", "CookedBeef", "CookedBoarMeat", "DogMeat", "Dumpling"],
        ["EidarCheeseWedge", "EidarCheeseWheel", "ElsweyrFondue", "FirebrandWine", "Flin", "GarlicBread", "GoatCheeseWedge", "GoatCheeseWheel", "Gourd",
            "GreenApple"],
        ["GrilledChickenBreast", "GrilledLeeks", "Honey", "HoneyNutTreat", "HonningbrewMead", "HorkerAndAshYamStew", "HorkerLoaf", "HorkerMeat", "HorkerStew",
            "HorseHaunch"],
        ["HorseMeat", "JazbayCrostata", "JugOfMilk", "JuniperBerryCrostata", "Leek", "LegOfGoat", "LegofGoatRoast", "LongTaffyTreat", "MammothCheeseBowl",
            "MammothSnout"],
        ["MammothSteak", "Matze", "MudcrabLegs", "PheasantBreast", "PheasantRoast", "Pie", "Potato", "PotatoBread", "PotatoSoup", "RabbitHaunch"],
        ["RawBeef", "RawRabbitLeg", "RedApple", "SackOfFlour", "SalmonMeat", "SalmonSteak", "SalmonSteakHF", "SearedSlaughterfish", "Shein",
            "SlicedEidarCheese"],
        ["SlicedGoatCheese", "SnowberryCrostata", "SoulHusk", "SpicedWine", "SteamedMudcrabLegs", "Suitou", "Sujamma", "SurilieBrothersWine", "SweetRoll"],
        ["Tomato", "TomatoSoup", "VegetableSoup", "VelvetLeChance", "Venison", "VenisonChop", "VenisonStew", "Wine01", "Wine02"],
    ];

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Needs = Groups.Index()
        .SelectMany(g => g.Item.Select(food => (Food: Prefix + food, Group: $"EASKID_Group{g.Index + 1:00}")))
        .ToDictionary(f => f.Food, IReadOnlyList<string> (f) => ["EASKID_All", f.Group], StringComparer.Ordinal);

    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        new(Name, Prefix, ItemTypes.Ingestible, ExclusiveGroup: "EAS", Group: "EAS", GroupName: Name,
            Created: Needs.Keys.ToHashSet(StringComparer.Ordinal), CreatedBy: "TaberuAnimation.esp", Needs: Needs),
    ];
}
