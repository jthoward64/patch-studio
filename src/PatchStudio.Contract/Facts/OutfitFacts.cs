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

    // a piece that is no outfit's body leaves its clothes unasked; one on the head, hands or a shield its shoes and legs too
    private static readonly FactIs NotBody = new("piece", "helmet", "hat", "armorHands", "clothingHands", "armorFeet", "clothingFeet", "shield", "circlet", "necklace", "ring");
    private static readonly FactIs NotWorn = new("piece", "helmet", "hat", "armorHands", "clothingHands", "shield", "circlet", "necklace", "ring");

    // a hat can be a hooded cloak, hanging as a cape and over the rear
    private static readonly FactIs NotCloak = new("piece", "helmet", "armorHands", "clothingHands", "armorFeet", "clothingFeet", "shield", "circlet", "necklace", "ring");

    // an outfit covering all leaves what is under it unasked, and has nothing to flash
    private static readonly FactIs CoversAll = new("whole", "coversAll");

    private static readonly FactIs[] Body = [NotBody];
    private static readonly FactIs[] Under = [NotBody, CoversAll];

    // a short skirt is a front and a rear curtain already
    private static readonly FactIs[] Curtained = [NotBody, CoversAll, new("skirt", "short", "mini")];

    // bikini armor is a bra and a bottom with skin between, nothing over them; nearly naked effectively covers nothing, as ANDD's guide has it
    private static readonly FactIs Bikini = new("look", "bikiniArmor");
    private static readonly FactIs NearlyNaked = new("whole", "nearlyNaked");

    // a top that covers anything, which its details describe
    private static readonly FactIs Topped = new("top", "covered", "cleavage", "lowCut", "chestOnly", "small");

    private static readonly FactIs Legwear = new("legs", "stockings", "tights", "leggings");

    // a short skirt rides up less than a mini
    private static readonly FactDefault[] ShortRisk = [new(new("skirt", "short"), "low")];

    /// <summary>Every fact, in the order asked.</summary>
    public static IReadOnlyList<OutfitFact> All { get; } =
    [
        new("sex", ["female", "male", "both"]),
        new("piece", ["armorBody", "clothingBody", "helmet", "hat", "armorHands", "clothingHands", "armorFeet", "clothingFeet", "shield", "circlet", "necklace", "ring"]),
        new("whole", ["nearlyNaked", "effectivelyNaked", "coversAll"], HiddenWhen: Body),
        // what kind of body outfit it is, one to a piece
        new("look", ["pretty", "erotic", "spandex", "lewdLeotard", "curtain", "bikiniArmor", "seeThrough", "halfNaked", "rubber"], HiddenWhen: Body),
        new("bondage", ["bondage"], HiddenWhen: Body),
        new("harness", ["harness"], HiddenWhen: Body),
        new("leather", ["leather"]),
        new("wealth", ["rich", "poor"]),
        new("armorTop", ["full", "breast", "lewd"], HiddenWhen: Body),
        new("top", ["covered", "cleavage", "lowCut", "chestOnly", "small", "noCover"], HiddenWhen: Body,
            RuledOut: [new(Bikini, ["covered", "cleavage", "lowCut", "chestOnly", "small"]), new(NearlyNaked, ["covered", "cleavage", "lowCut", "chestOnly", "small"]), new(CoversAll, ["noCover"])]),
        new("topSheer", Grades, [Topped], "opaque", HiddenWhen: Body),
        new("topTight", ["tight"], [Topped], HiddenWhen: Body),
        new("sleeves", ["sleeves", "sleeveless"], [Topped], HiddenWhen: Body),
        new("cropTop", ["cropTop"], [Topped], HiddenWhen: Body),
        new("halter", ["halter"], [Topped], HiddenWhen: Body),
        new("sideBoob", ["sideBoob"], [Topped], HiddenWhen: Body),
        new("frontOnly", ["frontOnly"], [Topped], HiddenWhen: Body),
        new("bra", ["bra", "bikini", "microBikini", "pasties", "noCover"], HiddenWhen: Under, RuledOut: [new(NearlyNaked, ["bra", "bikini", "microBikini"])]),
        new("braSheer", Grades, [new("bra", "bra", "bikini", "microBikini")], "opaque", HiddenWhen: Under),
        new("armorBottom", ["full", "butt", "lewd"], HiddenWhen: Body),
        new("bottom", ["pants", "shorts", "hotpants", "thongPants", "noCover"], HiddenWhen: Under, RuledOut: [new(Bikini, ["pants", "shorts"]), new(NearlyNaked, ["pants", "shorts", "hotpants"]), new(new("skirt", "long"), ["noCover"])]),
        new("bottomSheer", Grades, [new("bottom", "pants", "shorts", "hotpants", "thongPants")], "opaque", HiddenWhen: Under),
        new("bottomTight", ["tight"], [new("bottom", "pants", "shorts", "hotpants", "thongPants")], HiddenWhen: Under),
        new("skirt", ["long", "short", "mini", "micro", "showgirl"], HiddenWhen: Body, RuledOut: [new(NearlyNaked, ["long"])]),
        new("skirtSheer", Grades, [new("skirt", "long", "short", "mini", "micro", "showgirl")], "opaque", HiddenWhen: Body),
        new("skirtTight", ["tight"], [new("skirt", "long", "short", "mini", "micro", "showgirl")], HiddenWhen: Body),
        new("panties", ["panties", "thong", "gString", "cString", "pasties", "bananaHammock", "noCover"], HiddenWhen: Under, RuledOut: [new(NearlyNaked, ["panties", "thong", "bananaHammock"])]),
        new("pantiesSheer", Grades, [new("panties", "panties", "thong", "gString", "cString", "bananaHammock")], "opaque", HiddenWhen: Under),
        new("chestCurtain", ["curtain", "sheerCurtain"], HiddenWhen: Under),
        new("chestFlashRisk", Risks, [new("chestCurtain", "curtain", "sheerCurtain")], "medium", HiddenWhen: Under),
        new("pelvicCurtain", ["curtain", "sheerCurtain"], HiddenWhen: Curtained),
        new("pelvicFlashRisk", Risks, [new("pelvicCurtain", "curtain", "sheerCurtain"), new("skirt", "short", "mini")], "medium", HiddenWhen: Under, Defaults: ShortRisk),
        new("assCurtain", ["curtain", "sheerCurtain"], HiddenWhen: [NotCloak, CoversAll, new("skirt", "short", "mini")]),
        new("assFlashRisk", Risks, [new("assCurtain", "curtain", "sheerCurtain"), new("skirt", "short", "mini")], "medium", HiddenWhen: [NotCloak, CoversAll], Defaults: ShortRisk),
        new("shoes", ["heels", "killerHeels"], HiddenWhen: [NotWorn]),
        new("legs", ["stockings", "tights", "leggings"], HiddenWhen: [NotWorn]),
        new("legsSheer", Grades, [Legwear], "opaque", HiddenWhen: [NotWorn]),
        new("legsShiny", ["shiny"], [Legwear], HiddenWhen: [NotWorn]),
        new("cape", ["full", "mini"], HiddenWhen: [NotCloak]),
        new("nipples", Areas, HiddenWhen: Under),
        new("navel", Areas, HiddenWhen: Under),
        new("waist", Areas, HiddenWhen: Under),
        new("genitals", Areas, HiddenWhen: Under),
        new("modesty", ["modesty", "noModesty", "noModestyTop", "noModestyBottom", "noModestyAll"], HiddenWhen: Body),
    ];

    /// <returns>The fact with that ID; null for none.</returns>
    public static OutfitFact? Of(string id) => All.FirstOrDefault(f => f.Id == id);

    /// <returns>Whether a state of a fact can be said given the answers so far: not ruled out by another.</returns>
    public static bool Allowed(OutfitFact fact, string state, IReadOnlyDictionary<string, string> answers) =>
        !(fact.RuledOut?.Any(r => r.States.Contains(state) && r.When.Holds(answers)) ?? false);

    /// <returns>Whether a fact is asked given the answers so far.</returns>
    public static bool Asked(OutfitFact fact, IReadOnlyDictionary<string, string> answers) =>
        (fact.AskedWhen is not { } when || when.Any(w => w.Holds(answers))) && !(fact.HiddenWhen?.Any(w => w.Holds(answers)) ?? false);
}
