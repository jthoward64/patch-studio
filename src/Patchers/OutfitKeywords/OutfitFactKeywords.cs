// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Facts;
using static PatchStudio.Patchers.Kit.FactSay;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Which outfit keywords say which facts about an outfit, after the catalogue's links between vocabularies.</summary>
internal static class OutfitFactKeywords
{
    private static readonly string[] Tops = ["covered", "cleavage", "lowCut"];
    private static readonly string[] Bras = ["bra", "bikini", "microBikini"];
    private static readonly string[] Curtains = ["curtain", "sheerCurtain"];
    private static readonly (string Risk, string Suffix)[] Risks = [("low", "Low"), ("medium", ""), ("high", "High"), ("extreme", "Extreme"), ("ultra", "Ultra")];
    private static readonly (string Fact, string Name)[] Areas = [("nipples", "Nipples"), ("navel", "Navel"), ("waist", "Waist"), ("genitals", "Genitals")];

    // ANDD reads covering all as covering every layer
    public static IReadOnlyList<FactKeywords> All { get; } =
        [.. And(Women, "").Select(Covered), .. And(Men, "_Male").Select(Covered), .. Sla(), .. Orf(), .. Caekd(Women, ""), .. Caekd(Men, "M"), .. Modesty()];

    private static FactKeywords Covered(FactKeywords said) => said with { CoveredByAll = true };

    // the female set unsuffixed, the male set with _Male after its grade
    private static IEnumerable<FactKeywords> And(FactIs sex, string male)
    {
        var men = male.Length > 0;
        IEnumerable<FactKeywords> Graded(string garment, FactIs what, string grade) =>
            AndGrades.Select(g => Says($"AND_{garment}{g.Suffix}{male}", sex, what, Is(grade, g.Grade)));
        foreach (var entry in Graded("ArmorTop", Is("top", Tops), "topSheer")
            .Concat(Graded("Bra", Is("bra", Bras), "braSheer"))
            .Concat(Graded("ArmorBottom", Is("bottom", "pants", "shorts", "thongPants"), "bottomSheer"))
            .Concat(Graded("Hotpants", Is("bottom", "hotpants"), "bottomSheer"))
            .Concat(Graded("Underwear", Is("panties", "panties"), "pantiesSheer"))
            .Concat(Graded("Thong", Is("panties", "thong", "gString"), "pantiesSheer")))
        {
            yield return entry;
        }
        foreach (var (garment, fact, state) in new[] { ("ArmorTop", "top", "noCover"), ("Bra", "bra", "noCover"), ("ArmorBottom", "bottom", "noCover"), ("Underwear", "panties", "noCover") })
        {
            yield return Says($"AND_{garment}_NoCover{male}", sex, Is(fact, state));
        }
        foreach (var (grade, suffix) in AndGrades)
        {
            yield return men
                ? Says($"AND_BananaHammock{suffix}", sex, Is("panties", "bananaHammock"), Is("pantiesSheer", grade))
                : Says($"AND_CString{suffix}", sex, Is("panties", "cString"), Is("pantiesSheer", grade));
            yield return Says(men ? $"AND_HimboSkirt{suffix}" : $"AND_ShowgirlSkirt{suffix}", sex, Is("skirt", "showgirl"), Is("skirtSheer", grade));
        }
        // ANDD's miniskirt is a front and a rear curtain at once, as a short skirt is; a long one covers as a bottom does, which reads as no bottom of its own
        yield return Says($"AND_Miniskirt{male}", sex, Is("skirt", "short", "mini"), Is("skirtSheer", "opaque"));
        yield return Says($"AND_MiniskirtT{male}", sex, Is("skirt", "short", "mini"), Is("skirtSheer", "low", "medium", "high"));
        foreach (var (grade, suffix) in AndGrades)
        {
            yield return Writes($"AND_ArmorBottom{suffix}{male}", sex, Is("skirt", "long"), Is("skirtSheer", grade));
        }
        yield return Says($"AND_Microskirt{male}", sex, Is("skirt", "micro"));
        yield return Says($"AND_NipplePasties{male}", sex, Is("bra", "pasties"));
        if (!men)
        {
            yield return Says("AND_VaginaPasties", sex, Is("panties", "pasties"));
        }
        foreach (var area in new[] { "Chest", "Pelvic", "Ass" })
        {
            var fact = char.ToLowerInvariant(area[0]) + area[1..];
            yield return Says($"AND_{area}Curtain{male}", sex, Is($"{fact}Curtain", "curtain"));
            yield return Says($"AND_{area}CurtainT{male}", sex, Is($"{fact}Curtain", "sheerCurtain"));
            foreach (var (risk, suffix) in Risks)
            {
                yield return Says($"AND_{area}FlashRisk{suffix}{male}", sex, Is($"{fact}FlashRisk", risk));
            }
        }
        yield return Says($"AND_NearlyNaked{male}", sex, Is("whole", "nearlyNaked"));
        yield return Says($"AND_EffectivelyNaked{male}", sex, Is("whole", "effectivelyNaked"));
        yield return Says($"AND_CoversAll{male}", sex, Is("whole", "coversAll"));
    }

    // a piece of one half alone is SexLab Aroused's top or bottom part; a piece of both halves, or a whole outfit or look, is neither. A
    // rear curtain alone hangs off a cape as often as a bottom, so it makes no half
    private static IEnumerable<FactKeywords> Parts()
    {
        FactIs[] top = [Is("top", Tops), Is("bra", [.. Bras, "pasties"]), Is("chestCurtain", Curtains)];
        FactIs[] bottom =
        [
            Is("bottom", "pants", "shorts", "hotpants", "thongPants"), Is("skirt", "long", "short", "mini", "micro", "showgirl"),
            Is("panties", "panties", "thong", "gString", "cString", "pasties"), Is("pelvicCurtain", Curtains),
        ];
        // none of a half's garments, a no-cover answer being none
        static FactIs[] Bare(FactIs[] half) => [.. half.Select(g => Is(g.Fact, [OutfitFacts.None, .. OutfitFacts.Of(g.Fact)!.States.Except(g.States)]))];
        return
        [
            .. top.Select(g => Writes("SLA_ArmorPartTop", [Women, g, Is("whole", OutfitFacts.None), Is("look", OutfitFacts.None), .. Bare(bottom)])),
            .. bottom.Select(g => Writes("SLA_ArmorPartBottom", [Women, g, Is("whole", OutfitFacts.None), Is("look", OutfitFacts.None), .. Bare(top)])),
        ];
    }

    // SexLab Aroused reads women's outfits
    private static IEnumerable<FactKeywords> Sla() =>
    [
        .. Parts(),
        Says("SLA_Brabikini", Women, Is("bra", Bras)),
        Says("SLA_PastiesNipple", Women, Is("bra", "pasties")),
        Says("SLA_PantsNormal", Women, Is("bottom", "pants", "shorts")),
        Says("SLA_MicroHotpants", Women, Is("bottom", "hotpants")),
        Says("SLA_FullSkirt", Women, Is("skirt", "long")),
        Says("SLA_MiniSkirt", Women, Is("skirt", "short", "mini")),
        Says("SLA_MicroSkirt", Women, Is("skirt", "micro")),
        Says("SLA_ShowgirlSkirt", Women, Is("skirt", "showgirl")),
        Says("SLA_PantiesNormal", Women, Is("panties", "panties")),
        Says("SLA_ThongT", Women, Is("panties", "thong")),
        Says("SLA_ThongGstring", Women, Is("panties", "gString")),
        Says("SLA_ThongCString", Women, Is("panties", "cString")),
        Says("SLA_PastiesCrotch", Women, Is("panties", "pasties")),
        Says("SLA_PelvicCurtain", Women, Is("pelvicCurtain", Curtains)),
        Says("SLA_BootsHeels", Women, Is("shoes", "heels")),
        Says("SLA_KillerHeels", Women, Is("shoes", "killerHeels")),
        Says("SLA_HasStockings", Women, Is("legs", "stockings", "tights")),
        Says("SLA_HasSleeves", Women, Is("sleeves", "sleeves")),
        Says("SLA_ArmorHarness", Women, Is("harness", "harness")),
        Says("SLA_ArmorBondage", Women, Is("bondage", "bondage")),
        Says("SLA_HasLeggings", Women, Is("legs", "leggings")),
        Says("SLA_ArmorCapeFull", Women, Is("cape", "full")),
        Says("SLA_ArmorCapeMini", Women, Is("cape", "mini")),
        // the main cuirass keywords, one to a piece in the body slot
        Says("SLA_ArmorPretty", Women, Is("look", "pretty")),
        Says("EroticArmor", Women, Is("look", "erotic")),
        Says("SLA_ArmorSpendex", Women, Is("look", "spandex")),
        Says("SLA_ArmorLewdLeotard", Women, Is("look", "lewdLeotard")),
        Says("SLA_ArmorCurtain", Women, Is("look", "curtain")),
        Says("SLA_ArmorHalfNakedBikini", Women, Is("look", "bikiniArmor")),
        Says("SLA_ArmorTransparent", Women, Is("look", "seeThrough")),
        Says("SLA_ArmorHalfNaked", Women, Is("look", "halfNaked")),
        Says("SLA_ArmorRubber", Women, Is("look", "rubber")),
    ];

    // Outfit Recognition Framework reads anyone's outfit
    private static IEnumerable<FactKeywords> Orf() =>
    [
        Says("ORF_Leather", Is("leather", "leather")),
        // tight says no one garment, so it is written for each and read for none
        Writes("ORF_Tight", Is("topTight", "tight")),
        Writes("ORF_Tight", Is("bottomTight", "tight")),
        Writes("ORF_Tight", Is("skirtTight", "tight")),
        Writes("ORF_Tight", Is("look", "spandex")),
        Says("ORF_Bra", Is("bra", Bras)),
        Says("ORF_Underwear", Is("panties", "panties")),
        Says("ORF_Cleavage", Is("top", "cleavage", "lowCut")),
        Says("ORF_ShortSkirt", Is("skirt", "short", "mini", "micro")),
        Says("ORF_NearlyNaked", Is("whole", "nearlyNaked")),
        Says("ORF_Revealing", Is("look", "erotic")),
    ];

    // an area exposed by underwear counts only on an item marked as underwear
    private static IEnumerable<FactKeywords> Caekd(FactIs sex, string male) =>
        Areas.SelectMany(area => new[]
        {
            Says($"Covered{area.Name}{male}", sex, Is(area.Fact, "covered")),
            Writes($"Covered{area.Name}{male}", sex, Is("whole", "coversAll")),
            Says($"Exposed{area.Name}{male}", sex, Is(area.Fact, "exposed")),
            Says([$"UWExposed{area.Name}{male}", "ClothingUnderwear"], sex, Is(area.Fact, "exposedUnderwear")),
        });

    // Dynamic Feminine Female Modesty Animations animates women alone
    private static IEnumerable<FactKeywords> Modesty() =>
    [
        Says("Modesty", Women, Is("modesty", "modesty")),
        Says("NoModesty", Women, Is("modesty", "noModesty")),
        Says("NoModestyTop", Women, Is("modesty", "noModestyTop")),
        Says("NoModestyBottom", Women, Is("modesty", "noModestyBottom")),
        Says("NoModestyAll", Women, Is("modesty", "noModestyAll")),
    ];
}
