// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>CAEKD's keywords by body area and sex, from its editor IDs: covered, exposed, or exposed by underwear, the area, then <c>M</c> for male.</summary>
/// <remarks>Covered and exposed exclude each other by the catalogue's opposites.</remarks>
internal static partial class CaekdSections
{
    public static OutfitSection Of(string editorId) =>
        Area().Match(editorId) is { Success: true } area
            ? new(
                area.Groups["male"].Success ? Strings.FormatSectionMaleArea(area.Groups["area"].Value) : Strings.FormatSectionFemaleArea(area.Groups["area"].Value),
                Region: area.Groups["area"].Value is "Nipples" or "Navel" ? BodyRegions.Top : BodyRegions.Bottom)
            : new(Strings.SectionOther, Region: BodyRegions.Other);

    [GeneratedRegex("^(UW)?(Exposed|Covered)(?<area>[A-Z][a-z]+)(?<male>M)?$")]
    private static partial Regex Area();
}
