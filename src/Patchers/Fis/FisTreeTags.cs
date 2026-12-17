// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.Patchers.Fis;

/// <summary>
/// Where the FIS picker shows tags in no taggroup, ones addons define and ones only other addons file; and as <c>Also</c>,
/// tags that fit a group beside the one FIS files them in.
/// </summary>
internal static partial class FisTreeTags
{
    public static readonly Func<string, bool> Pistols = In("SPLS", "BPLS", "RVR", "Nailgun");

    public static readonly Func<string, bool> Rifles = In("BLP", "BLPS");

    public static readonly Func<string, bool> Heavy = In("BaseballLauncher", "ChiGrenLauncher", "PipeGrenLauncher", "SawbladeLauncher");

    // blast, flash and smoke
    public static readonly Func<string, bool> Grenades = In("BLS", "FLS", "SMK");

    public static readonly Func<string, bool> Mines = In("Fireworks", "FireworksShell");

    public static readonly Func<string, bool> PowerArmor = In("PA_T51C", "PA Frame");

    public static readonly Func<string, bool> ClothingPacks = In("Vtaw6Bikini");

    public static readonly Func<string, bool> Conditions = t => t.StartsWith("!!!", StringComparison.Ordinal) || t.StartsWith("M_", StringComparison.Ordinal);

    public static readonly Func<string, bool> Clothing = In("Skull");

    public static readonly Func<string, bool> RawIngredients = In("Bait", "Ingredient");

    public static readonly Func<string, bool> Valuables = In("TRS");

    public static readonly Func<string, bool> Models = In("CollModel");

    public static readonly Func<string, bool> Devices = In("Bin", "NV", "SS2Binoculars", "Vitomatic");

    public static readonly Func<string, bool> Settings = In("OtherALCH");

    public static readonly Func<string, bool> Camping = In("Camping");

    public static readonly Func<string, bool> Scrap = In("Nail", "PBT", "PLT", "BTP", "CardScrap", "tetsstts", "Camera");

    public static readonly Func<string, bool> AmmoParts = t => AmmoPartPattern().IsMatch(t);

    public static readonly Func<string, bool> AmmoEnergy = In("AmmoAtom", "AmmoCryo", "AmmoPlasma");

    public static readonly Func<string, bool> AmmoOther = In("AmmoShard", "AmmoFilm");

    public static readonly Func<string, bool> WeaponParts = t => WeaponPartPattern().IsMatch(t);

    public static readonly Func<string, bool> MeleeMods = t => MeleeModPattern().IsMatch(t);

    public static readonly Func<string, bool> ArmorMods = In(
        "Padded", "LeadLined", "AsbestosLined", "Cushioned", "CustomFit", "DeepPocketed", "Pocketed", "Dense", "Lightweight", "UltraLight", "Sleek",
        "Strengthened", "Braced", "Muffled", "Pneumatic", "Aerodynamic", "Stabilized", "BioComm", "Brawling");

    public static readonly Func<string, bool> PowerArmorMods = In(
        "AssistServos", "Calibrated", "Cleanser", "CoreAssembly", "Database", "Dynamo", "EmerProtocols", "EyeSensor", "Headlamp", "Hydraulic", "Impact",
        "Kinetic", "MedicPump", "Optimized", "RadScrubbers", "Reactive", "ReconSensor", "StealthB", "Targeting", "TeslaCoils", "Vats", "WeldedRebar", "Fist");

    // Automatron's parts, not the Robot quest tag
    public static readonly Func<string, bool> RobotParts = t => t.Length > "Robot".Length && t.StartsWith("Robot", StringComparison.Ordinal);

    public static readonly Func<string, bool> GeneralMods = t => GeneralModPattern().IsMatch(t);

    public static readonly Func<string, bool> Quests = In(
        "Brotherhood", "Minutemen", "Institute", "Railroad", "VaultTec", "Companion", "Quest", "MainQuest", "DiamondCity", "Goodneighbor", "Cabot", "Robot",
        "FarHarbor", "Acadia", "Atom", "Harbor", "NukaWorld", "Raid", "Vault4", "Storyteller", "Military", "GRS", "MrJC", "SS2Leader", "MAXGoggle",
        "MAXSmile", "GFH", "Ghoul", "BOG",
        "Enclave", "TheLaw");

    public static readonly Func<string, bool> Locations = In("Skylane", "Camper", "RedRocket");

    public static readonly Func<string, bool> Radio = In("Radio", "xRadio", "Broadcast", "Distress", "Warning", "SilverShroud");

    public static readonly Func<string, bool> Symbols = In(
        "Fire", "SkullCowboy", "Atom2", "Anarchy", "Energy", "StarOutline", "Defense2", "Biohazard", "Water", "Water2", "Pipboy", "Devil", "VGR", "WP", "RS");

    public static readonly Func<string, bool> SimSettlements = t => SimPattern().IsMatch(t);

    public static readonly Func<string, bool> Flags = In("CA", "CN", "DE", "Enc", "FR", "IT", "KZ", "N7", "RU", "UA", "USA", "USSR", "UZ", "VE");

    public static readonly Func<string, bool> StoryWealth = In("SW");

    public static readonly Func<string, bool> AlsoFist = In("MetalGlove");

    public static readonly Func<string, bool> AlsoBlade = In("LaserSword", "PlasmaKatana");

    public static readonly Func<string, bool> AlsoPistols = In("LaserPistol", "PlasmaPistol", "InstitutePistol", "RadiumPistol", "ZapPistol", "AlienGun");

    public static readonly Func<string, bool> AlsoShotguns = In("HeavyShotgun", "GaussShotgun");

    public static readonly Func<string, bool> AlsoRifles = In(
        "LaserRifle", "PlasmaRifle", "GaussRifle", "InstituteRifle", "RadiumRifle", "EnergyRifle", "ZapRifle", "LaserMusket");

    public static readonly Func<string, bool> AlsoHeavy = In("Cryo", "HarpoonGun", "SolarCannon", "BFG");

    public static readonly Func<string, bool> AlsoEnergy = In(
        "Tesla", "TeslaCannon", "GatlingLaser", "GatlingPlasma", "AlienAtomizer", "AlienDisintegrator", "ProtoGauss", "SolarCannon", "LaserSword", "PlasmaKatana");

    public static readonly Func<string, bool> AlsoHeadwear = t => t.StartsWith("Hg", StringComparison.Ordinal) || t is "Headband" or "Helmet" or "FullHelmet";

    public static readonly Func<string, bool> AlsoAccessories = In("Pack", "PackLow", "Pouch", "Jetpack");

    public static readonly Func<string, bool> AlsoUnderarmor = In("UnderBOS", "VaultOutfit");

    public static readonly Func<string, bool> AlsoGearSets = In("Enclave");

    public static readonly Func<string, bool> AlsoMedicine = In("MedRobot");

    public static readonly Func<string, bool> AlsoChems = In("StealthBoy");

    public static readonly Func<string, bool> AlsoRawFood = In("Meat", "Vegetables", "Leaf", "Shroom");

    public static readonly Func<string, bool> AlsoDrinks = In("Water", "Water2");

    public static readonly Func<string, bool> AlsoValuables = In("Locket", "PocketWatch", "Dogtags");

    public static readonly Func<string, bool> AlsoToys = t => t.StartsWith("Toy", StringComparison.Ordinal) || t is "PoolBall" or "BowlingBall" or "Gnome";

    public static readonly Func<string, bool> AlsoBoardgames = In("Boardgame", "Chess", "Card", "TradeCard", "Postcard");

    public static readonly Func<string, bool> AlsoDevices = In("Pipboy", "Lockpick");

    public static readonly Func<string, bool> AlsoQuestItems = In("MainQuest");

    public static readonly Func<string, bool> AlsoAmmoEnergy = In("Fire", "Energy", "Cryo", "Plasma", "Gamma", "Gauss", "Atom2");

    public static readonly Func<string, bool> AlsoAmmoOther = In("SyringerDart", "Biohazard");

    public static readonly Func<string, bool> AlsoLocations = In("DiamondCity", "Goodneighbor", "FarHarbor", "Acadia", "Harbor", "NukaWorld");

    public static readonly Func<string, bool> AlsoRadio = In("Military", "SettingsRadio");

    private static Func<string, bool> In(params string[] tags)
    {
        var set = tags.ToHashSet(StringComparer.Ordinal);
        return set.Contains;
    }

    // bullets, shell cases, primers and ammo boxes
    [GeneratedRegex(@"^(BLT\d|SLC\d|ZNC|SHT|CPS|CPF|ABX1?)$")]
    private static partial Regex AmmoPartPattern();

    [GeneratedRegex(@"^(BRL\d|SGT\d|MZL\d|RCV\d|STC\d|MGZ\d|FRG\d|GRP\d|TRG|BPD|ERL|RLD|Rump|Empty|Barrel\w*|Receiver\w*|Sight\w+|Muzzle\w+|Mag|MagDrum\w*|MagQuick|Grip|Stock\w+|Bayonet|Compensator|Suppressor|Capacitor\w*|Quad|Triple|Crosshair|CrossDot)$")]
    private static partial Regex WeaponPartPattern();

    [GeneratedRegex(@"^(Bladed|Barbed|Serrated|Spiked|Heavy|Heavy_\w+|Electrified|Heated|Stun|Chain|Sharp|Rocket|Rocket_\w+|Weighted)$")]
    private static partial Regex MeleeModPattern();

    [GeneratedRegex(@"^(Mod|Mod_\w+|Null|Null_\w+|Paint|Paint_\w+|ModCrate|Tier\d\d|Increase|Decrease|Quick)$")]
    private static partial Regex GeneralModPattern();

    // Sim Settlements plot types by their prefixes, and 4estGimp's settlement tags
    [GeneratedRegex(@"^(Sim\w+|SS|SS2|AG\w+|CO\d\w+|IN\d?\w+|MA[a-z]\w*|RE[A-Za-z]\w*|RH|Hall|Leader|ILS2?|WV1?|WWG|JT2|JTF|OverG|PRA|Study|VFX|IC|Flag|00RND|01RND)$")]
    private static partial Regex SimPattern();
}
