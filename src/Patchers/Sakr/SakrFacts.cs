// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Facts;
using static PatchStudio.Patchers.Kit.FactSay;

namespace PatchStudio.Patchers.Sakr;

/// <summary>Which SAKR keywords say which facts about an outfit; the men's set ends in <c>_MALE</c>.</summary>
internal static class SakrFacts
{
    private static readonly string[] Sheer = ["low", "medium", "high"];

    public static IReadOnlyList<FactKeywords> All { get; } = [.. Set(Women, ""), .. Set(Men, "_MALE")];

    private static IEnumerable<FactKeywords> Set(FactIs sex, string male)
    {
        FactKeywords Kw(string name, params FactIs[] when) => Says($"sakr_kwd_{name}{male}", [sex, .. when]);
        yield return Kw("topFull", Is("top", "covered"));
        yield return Kw("topTagSheer", Is("topSheer", Sheer));
        yield return Kw("topTagTight", Is("topTight", "tight"));
        yield return Kw("topTagTankTop", Is("sleeves", "sleeveless"));
        yield return Kw("pantsLong", Is("bottom", "pants"));
        yield return Kw("pantsShorts", Is("bottom", "shorts"));
        yield return Kw("pantsHotPants", Is("bottom", "hotpants"));
        yield return Kw("pantsThong", Is("bottom", "thongPants"));
        yield return Kw("pantsTagSheer", Is("bottomSheer", Sheer));
        yield return Kw("pantsTagTight", Is("bottomTight", "tight"));
        yield return Kw("pantyNormal", Is("panties", "panties"));
        yield return Kw("pantyThong", Is("panties", "thong"));
        yield return Kw("pantyGString", Is("panties", "gString"));
        yield return Kw("pantyTagSheer", Is("pantiesSheer", Sheer));
        yield return Kw("shoesHighHeels", Is("shoes", "heels"));
        yield return Kw("shoesKillerHeels", Is("shoes", "killerHeels"));
        yield return Kw("stockingsLong", Is("legs", "stockings"));
        yield return Kw("stockingsTagSheer", Is("legsSheer", Sheer));
        yield return Kw("stockingsTagShiny", Is("legsShiny", "shiny"));
        yield return Kw("topTagCropTop", Is("cropTop", "cropTop"));
        yield return Kw("topTagHalterTop", Is("halter", "halter"));
        yield return Kw("armorTopFull", Is("armorTop", "full"));
        yield return Kw("armorTopBreast", Is("armorTop", "breast"));
        yield return Kw("armorTopLewd", Is("armorTop", "lewd"));
        yield return Kw("armorBottomFull", Is("armorBottom", "full"));
        yield return Kw("armorBottomButt", Is("armorBottom", "butt"));
        yield return Kw("armorBottomLewd", Is("armorBottom", "lewd"));
        if (male.Length == 0)
        {
            yield return Kw("topCleavage", Is("top", "cleavage"));
            yield return Kw("topLowCutCleavage", Is("top", "lowCut"));
            yield return Kw("braNormal", Is("bra", "bra"));
            yield return Kw("braBikini", Is("bra", "bikini"));
            yield return Kw("braMicroBikini", Is("bra", "microBikini"));
            yield return Kw("braTagSheer", Is("braSheer", Sheer));
            yield return Kw("skirtLong", Is("skirt", "long"));
            yield return Kw("skirtShort", Is("skirt", "short"));
            yield return Kw("skirtMini", Is("skirt", "mini"));
            yield return Kw("skirtMicro", Is("skirt", "micro"));
            yield return Kw("skirtTagSheer", Is("skirtSheer", Sheer));
            yield return Kw("skirtTagTight", Is("skirtTight", "tight"));
            yield return Kw("topTagSideBoob", Is("sideBoob", "sideBoob"));
        }
        else
        {
            yield return Kw("topBreast", Is("top", "chestOnly"));
            yield return Kw("topSmallCoverage", Is("top", "small"));
            yield return Kw("topTagFrontTorso", Is("frontOnly", "frontOnly"));
        }
    }
}
