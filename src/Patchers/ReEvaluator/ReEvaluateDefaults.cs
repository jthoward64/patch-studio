// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://github.com/matortheeternal/TES5EditScripts abe8a57fd6f73c9ad4e1f734800f0b519f176fd3: Edit Scripts/AT - Re-Evaluator v1.0.pas

using PatchStudio.Contract;

namespace PatchStudio.Patchers.ReEvaluator;

/// <summary>The script's own rules: the most valuable material a recipe uses scales the worth of its ingredients.</summary>
internal static class ReEvaluateDefaults
{
    public static IReadOnlyList<TableRow> Rules { get; } =
    [
        I("DaedraHeart", "2.5"),
        I("DragonBone", "2.5"),
        I("DragonScales", "2.5"),
        I("IngotGold", "2.5"),
        I("IngotEbony", "2.25"),
        I("ingotSilver", "2.25"),
        I("IngotMalachite", "2.25"),
        I("IngotOrichalcum", "2.0"),
        new TableRow([ReEvaluateRules.HasPerkCondition, "AdvancedArmors", "2.0", "true"]),
        I("IngotDwarven", "1.75"),
        I("IngotIMoonstone", "1.75"),
        I("IngotQuicksilver", "1.75"),
        I("IngotSteel", "1.5"),
        I("IngotCorundum", "1.5"),
        I("IngotIron", "1.5"),
        I("Leather01", "1.5"),
    ];

    private static TableRow I(string editorId, string multiplier) => new([ReEvaluateRules.HasItem, editorId, multiplier, "true"]);
}
