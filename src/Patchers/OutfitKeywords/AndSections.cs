// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>
/// Advanced Nudity Detection's keywords by garment, curtain or flash risk area, from its editor IDs: <c>AND_</c>, the part, then a
/// see-through level or no cover, then <c>_Male</c> for the male set.
/// </summary>
/// <remarks>
/// Its armor scans settle each part on one keyword, the opaque one first, then the see-through levels, then no cover, and each
/// curtain's flash risk on its lowest level (AND_FemaleArmorScan.psc, AND_MaleArmorScan.psc, FullAnalyze); a top's or bottom's no
/// cover keyword they read apart from that.
/// </remarks>
internal static partial class AndSections
{
    // parts whose no cover keyword the scans read as the last step of the part's own choice
    private static readonly HashSet<string> NoCoverInChoice = [with(StringComparer.Ordinal), "Bra", "Underwear", "Thong"];

    private static readonly HashSet<string> TopParts = [with(StringComparer.Ordinal), "Bra", "ArmorTop", "ChestCurtain", "Chest"];

    private static readonly HashSet<string> BottomParts =
    [
        with(StringComparer.Ordinal), "Underwear", "Thong", "CString", "Hotpants", "Miniskirt", "ArmorBottom", "PelvicCurtain", "Pelvic", "AssCurtain", "Ass",
        "ShowgirlSkirt", "HimboSkirt", "BananaHammock",
    ];

    // parts made of a single keyword, listed together
    private static readonly HashSet<string> Single =
    [
        with(StringComparer.Ordinal), "CoversAll", "NearlyNaked", "Microskirt", "NipplePasties", "VaginaPasties", "Ignore", "EffectivelyNaked",
    ];

    public static OutfitSection Of(string editorId)
    {
        if (FlashRisk().Match(editorId) is { Success: true } risk)
        {
            var area = risk.Groups["area"].Value + "FlashRisk";
            return new(DisplayNames.FromEditorId(area), Exclusive(area, risk.Groups["male"].Success), Region: Region(risk.Groups["area"].Value));
        }
        if (Part().Match(editorId) is not { Success: true } part || Single.Contains(part.Groups["part"].Value))
        {
            return new(Strings.SectionOther, Region: BodyRegions.Other);
        }
        var name = part.Groups["part"].Value;
        var noCover = part.Groups["level"].Value == "_NoCover";
        return new(DisplayNames.FromEditorId(name), noCover && !NoCoverInChoice.Contains(name) ? null : Exclusive(name, part.Groups["male"].Success), Region: Region(name));
    }

    private static string Region(string part) => TopParts.Contains(part) ? BodyRegions.Top : BottomParts.Contains(part) ? BodyRegions.Bottom : BodyRegions.Other;

    private static string Exclusive(string part, bool male) => male ? $"AND/{part}/Male" : $"AND/{part}";

    [GeneratedRegex("^AND_(?<area>Chest|Pelvic|Ass)FlashRisk(Low|High|Extreme|Ultra)?(?<male>_Male)?$")]
    private static partial Regex FlashRisk();

    [GeneratedRegex("^AND_(?<part>[A-Za-z]+?)(?<level>T_Low|T_High|T|_NoCover)?(?<male>_Male)?$")]
    private static partial Regex Part();
}
