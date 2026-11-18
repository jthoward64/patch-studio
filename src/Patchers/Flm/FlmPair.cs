// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Flm;

/// <summary>A key adding a pair of forms to two vanilla form lists, both or neither (FormListType.hpp:8-37, Manipulator.hpp:640-660).</summary>
/// <param name="Key">The key as written.</param>
/// <param name="Apply">When FLM applies its pairs.</param>
/// <param name="First">The editor ID of the list the first form goes in.</param>
/// <param name="Second">The editor ID of the list the second form goes in.</param>
internal sealed record FlmPair(string Key, FlmApply Apply, string First, string Second)
{
    /// <summary>The pair keys FLM applies, in the order it applies them; DragonbornSpiderCrafting is read but never applied.</summary>
    public static IReadOnlyList<FlmPair> Applied { get; } =
    [
        new("Plant", FlmApply.Plant, "flPlanterPlantableItem", "flPlanterPlantedFlora"),
        new("AtronachForge", FlmApply.AtronachForge, "AtrFrgAtronachForgeRecipeList", "AtrFrgAtronachForgeResultList"),
        new("AtronachForgeSigil", FlmApply.AtronachForgeSigil, "AtrFrgSigilStoneRecipeList", "AtrFrgSigilStoneResultList"),
    ];

    /// <summary>The pair whose lists these are, first list first; null for any other two lists.</summary>
    public static FlmPair? Of(string? first, string? second) =>
        Applied.FirstOrDefault(p => p.First.Equals(first, StringComparison.OrdinalIgnoreCase) && p.Second.Equals(second, StringComparison.OrdinalIgnoreCase));
}
