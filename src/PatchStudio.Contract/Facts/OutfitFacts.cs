// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Facts;

/// <summary>The facts about an outfit every outfit vocabulary's keywords can be read as and written from, in the order they are asked.</summary>
public static class OutfitFacts
{
    /// <summary>The state of a fact for an outfit with none of it, such as no bra.</summary>
    public const string None = "none";

    private static readonly string[] Grades = ["opaque", "low", "medium", "high"];

    private static readonly string[] Risks = ["low", "medium", "high", "extreme", "ultra"];

    private static readonly string[] Areas = ["covered", "exposed", "exposedUnderwear"];

    /// <summary>Every fact, in the order asked.</summary>
    public static IReadOnlyList<OutfitFact> All { get; } =
    [
        new("sex", ["female", "male", "both"]),
        new("piece", ["armorBody", "clothingBody", "helmet", "hat", "armorHands", "clothingHands", "armorFeet", "clothingFeet", "shield", "circlet"]),
        new("whole", ["erotic", "halfNaked", "bikiniArmor", "nearlyNaked", "coversAll"]),
        new("top", ["covered", "cleavage", "lowCut", "noCover"]),
        new("topSheer", Grades, [new("top", "covered", "cleavage", "lowCut")], "opaque"),
        new("bra", ["bra", "bikini", "microBikini", "pasties", "noCover"]),
        new("braSheer", Grades, [new("bra", "bra", "bikini", "microBikini")], "opaque"),
        new("bottom", ["pants", "shorts", "hotpants", "thongPants", "noCover"]),
        new("bottomSheer", Grades, [new("bottom", "pants", "shorts", "hotpants", "thongPants")], "opaque"),
        new("skirt", ["long", "short", "mini", "micro", "showgirl"]),
        new("skirtSheer", Grades, [new("skirt", "long", "short", "mini", "micro", "showgirl")], "opaque"),
        new("panties", ["panties", "thong", "gString", "cString", "pasties", "bananaHammock", "noCover"]),
        new("pantiesSheer", Grades, [new("panties", "panties", "thong", "cString", "bananaHammock")], "opaque"),
        new("chestCurtain", ["curtain", "sheerCurtain"]),
        new("chestFlashRisk", Risks, [new("chestCurtain", "curtain", "sheerCurtain")], "medium"),
        new("pelvicCurtain", ["curtain", "sheerCurtain"]),
        new("pelvicFlashRisk", Risks, [new("pelvicCurtain", "curtain", "sheerCurtain"), new("skirt", "mini", "micro")], "medium"),
        new("assCurtain", ["curtain", "sheerCurtain"]),
        new("assFlashRisk", Risks, [new("assCurtain", "curtain", "sheerCurtain"), new("skirt", "mini", "micro")], "medium"),
        new("shoes", ["heels", "killerHeels"]),
        new("legs", ["stockings", "leggings"]),
        new("cape", ["full", "mini"]),
        new("nipples", Areas),
        new("navel", Areas),
        new("waist", Areas),
        new("genitals", Areas),
        new("modesty", ["modesty", "noModesty", "noModestyTop", "noModestyBottom", "noModestyAll"]),
    ];

    /// <returns>The fact with that ID; null for none.</returns>
    public static OutfitFact? Of(string id) => All.FirstOrDefault(f => f.Id == id);

    /// <returns>Whether a fact is asked given the answers so far.</returns>
    public static bool Asked(OutfitFact fact, IReadOnlyDictionary<string, string> answers) => fact.AskedWhen is not { } when || when.Any(w => w.Holds(answers));
}
