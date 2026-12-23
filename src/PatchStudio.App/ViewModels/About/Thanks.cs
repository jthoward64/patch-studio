// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.About;

/// <summary>Someone else's work the app runs or follows without shipping any of it.</summary>
/// <param name="Name">What it is called.</param>
/// <param name="Authors">Who makes it.</param>
internal sealed record Thanks(string Name, string Authors)
{
    /// <summary>The programs it runs, then the frameworks whose rules and files its patchers work out as they do.</summary>
    public static IReadOnlyList<Thanks> All { get; } =
    [
        Of(ToolCredit.DynDolod),
        Of(ToolCredit.XLodGen),
        new("xEdit", "ElminsterAU"),
        Of(ToolCredit.FasterNgio),
        Of(ToolCredit.LipGenerator),
        Of(ToolCredit.XVaSynth),
        new("Base Object Swapper", "powerof3"),
        new("CLibUtil", "powerof3"),
        new("Complex Item Sorter", "M8r98a4f2"),
        new("CraftingCategories", "Parapets"),
        new("Description Framework", "Nightfallstorm"),
        new("Dynamic String Distributor", "SkyHorizon3"),
        new("FormList Manipulator", "MaskedRPGFan"),
        new("High Heels System", "P-K-0"),
        new("InventoryInjector", "Parapets"),
        new("Item Equip Restrictor", "powerof3"),
        new("Keyword Item Distributor", "powerof3"),
        new("Native Animation Framework", "Deweh"),
        new("Previsbine Checker", "PJMail"),
        new("RobCo Patcher", "Zzyxz"),
        new("SCOURGE", "GELUXRUM"),
        new("SkyPatcher", "Zzyxz"),
        new("Spell Perk Item Distributor", "powerof3"),
        new("The New Gentleman", "ModiLogist"),
        new("Wheeler", "dTry"),
    ];

    private static Thanks Of(ToolCredit tool) => new(tool.Name, tool.Authors);
}
