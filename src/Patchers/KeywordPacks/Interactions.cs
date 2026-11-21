// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.KeywordPacks;

/// <summary>Keywords that pick the animation for harvesting a plant, praying at a shrine or using an ingredient.</summary>
internal static class Interactions
{
    public const string Fpi = "First Person Interactions";

    public const string Dlh = "Dynamic Looting and Harvesting";

    public const string Ii = "Immersive Interactions";

    private static readonly IReadOnlySet<string> Flora = new HashSet<string> { "Flora" };

    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        new(Dlh, "LA_", Flora, Plugins: Plugins.Of("LootingAnimations.esp"), Group: "DLH", GroupName: Dlh),
        new(Fpi, "FP_", new HashSet<string> { "Activator" }, Only: new HashSet<string> { "FP_Shrine" }, Plugins: Plugins.Of("FirstPersonInteractions.esp"), Group: "FPI", GroupName: Fpi),
        new(Fpi, "FP_", Flora, Group: "FPI", GroupName: Fpi, Created: new HashSet<string> { "FP_HarvestFirewood" }, CreatedBy: "FirstPersonInteractions.esp"),
        // its script takes the first of these an ingredient carries
        new(Ii, "AR_", new HashSet<string> { "Ingredient" }, ExclusiveGroup: "AR_Ingredient", Group: "II", GroupName: Ii,
            Created: new HashSet<string> { "AR_IngredientSmall", "AR_IngredientBowl", "AR_IngredientBig" }, CreatedBy: "ImmersiveInteractions.esp"),
    ];
}
