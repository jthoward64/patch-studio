// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;
using static PatchStudio.Patchers.Kit.BodyChecks;
using static PatchStudio.Patchers.Kit.Terms;
using static PatchStudio.Patchers.OutfitKeywords.Rules;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Modesty Toggle's body piece keywords: whether a piece covers. The ones that block animations while worn are a choice, not a shape.</summary>
internal static class ModestyRules
{
    public static IReadOnlyList<CoverageRule> All { get; } =
    [
        Female("Modesty", [Covered("breasts", BreastSkin, 0.8), Covered("genitals", Vulva, 0.8)], BodyPieces),
        Male("Modesty", [Covered("genitals", Groin, 0.8)], BodyPieces),
        // a piece that leaves either bare
        .. Both("NoModesty", sex => [Open("genitals", Genitals(sex), 0.25)], BodyPieces),
        Female("NoModesty", [Open("breasts", BreastSkin, 0.25)], BodyPieces),
    ];
}
