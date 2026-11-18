// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Core.Records;

/// <summary>
/// What each biped slot is for: the game's own name, or for slots it leaves unnamed, what mods' menus call it, with what
/// real load orders put there in brackets.
/// </summary>
public static class BipedSlotNames
{
    private static readonly Dictionary<int, string> Skyrim = new()
    {
        [30] = "Head",
        [31] = "Hair",
        [32] = "Body",
        [33] = "Hands",
        [34] = "Forearms",
        [35] = "Amulet",
        [36] = "Ring",
        [37] = "Feet",
        [38] = "Calves",
        [39] = "Shield",
        [40] = "Tail",
        [41] = "Long hair",
        [42] = "Circlet",
        [43] = "Ears",
        [44] = "Face (gags, masks)",
        [45] = "Neck (collars, scarves)",
        [46] = "Chest, outer (cloaks, capes)",
        [47] = "Back (backpacks, wings)",
        [48] = "Misc (accessories, horns, body physics)",
        [49] = "Pelvis, outer (skirts, belts, pants)",
        [50] = "Decapitated head",
        [51] = "Decapitation",
        [52] = "Pelvis, under (panties, genitals)",
        [53] = "Right leg",
        [54] = "Left leg (stockings)",
        [55] = "Face, jewelry (blindfolds, glasses)",
        [56] = "Chest, under (bras)",
        [57] = "Shoulders (pauldrons)",
        [58] = "Left arm (harnesses)",
        [59] = "Right arm (cuffs)",
        [60] = "Misc (piercings, body physics)",
        [61] = "FX (nails)",
    };

    private static readonly Dictionary<int, string> Fallout4 = new()
    {
        [30] = "Hair, top",
        [31] = "Hair, long",
        [32] = "Head",
        [33] = "Body",
        [34] = "Left hand",
        [35] = "Right hand",
        [36] = "Torso, under armor",
        [37] = "Left arm, under armor",
        [38] = "Right arm, under armor",
        [39] = "Left leg, under armor",
        [40] = "Right leg, under armor",
        [41] = "Torso armor",
        [42] = "Left arm armor",
        [43] = "Right arm armor",
        [44] = "Left leg armor",
        [45] = "Right leg armor",
        [46] = "Headband",
        [47] = "Eyes",
        [48] = "Beard",
        [49] = "Mouth",
        [50] = "Neck",
        [51] = "Ring",
        [52] = "Scalp",
        [53] = "Decapitation",
        [54] = "Unnamed (backpacks)",
        [55] = "Unnamed",
        [56] = "Unnamed",
        [57] = "Unnamed",
        [58] = "Unnamed (earrings)",
        [59] = "Shield",
        [60] = "Pip-Boy",
        [61] = "FX",
    };

    public static IReadOnlyDictionary<int, string> For(GameRelease release) => release.ToCategory() switch
    {
        GameCategory.Skyrim => Skyrim,
        GameCategory.Fallout4 => Fallout4,
        _ => throw new NotSupportedException($"Unsupported game: {release}"),
    };
}
