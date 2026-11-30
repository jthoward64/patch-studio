// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>
/// CAEKD's keywords by sex and body area, from its editor IDs: covered, exposed, or exposed by underwear, the area, then <c>M</c> for male.
/// The rest serve both sexes.
/// </summary>
/// <remarks>Covered and exposed exclude each other by the catalogue's opposites.</remarks>
internal static partial class CaekdSections
{
    public static OutfitSection Of(string editorId) =>
        Area().Match(editorId) is { Success: true } area
            ? new(
                area.Groups["area"].Value,
                Region: area.Groups["area"].Value is "Nipples" or "Navel" ? BodyRegions.Top : BodyRegions.Bottom,
                Category: area.Groups["male"].Success ? Strings.GroupCaekdMale : Strings.GroupCaekdFemale)
            : new(Strings.SectionOther, Region: BodyRegions.Other, Category: Strings.GroupCaekdFemale, AlsoUnder: Strings.GroupCaekdMale);

    [GeneratedRegex("^(UW)?(Exposed|Covered)(?<area>[A-Z][a-z]+)(?<male>M)?$")]
    private static partial Regex Area();
}
