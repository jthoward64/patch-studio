// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://github.com/matortheeternal/TES5EditScripts abe8a57fd6f73c9ad4e1f734800f0b519f176fd3: Edit Scripts/AT - Re-Evaluator v1.0.pas

using System.Globalization;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.ReEvaluator;

/// <summary>An item's value from its forge recipe's ingredients, scaled by the rules that match, read in order.</summary>
internal static class ReEvaluateRules
{
    public const string HasItem = "item";
    public const string HasPerkCondition = "perk";
    public const string HasKeyword = "keyword";
    public const string NameContains = "name";
    public const string EditorIdContains = "editor-id";

    /// <param name="item">The item the recipe makes.</param>
    /// <param name="recipe">The recipe.</param>
    /// <param name="seen">The modlist the recipe's ingredients and conditions are read through, as <see cref="RecipeAsk.Modlist"/>.</param>
    /// <param name="rules">Condition, text, multiplier and else, per row.</param>
    public static int Value(IRecordContext item, IRecordContext recipe, IModlistContext seen, IReadOnlyList<TableRow> rules)
    {
        double value = ForgeRecipes.Worth(recipe, seen);
        ElseRows.Apply(
            // the script leaves out a row without text or multiplier before reading any
            rules.Where(r => r.Cells.Count == 4 && r.Cells[1].Length > 0 && r.Cells[2].Trim().Length > 0),
            r => r.Cells[3] == "true",
            r => Matches(item, recipe, seen, r.Cells[0], r.Cells[1]) && Scale(r.Cells[2], ref value));
        // Delphi turns a float into an integer with banker's rounding
        return (int)Math.Clamp(Math.Round(value, MidpointRounding.ToEven), 0, int.MaxValue);
    }

    private static bool Matches(IRecordContext item, IRecordContext recipe, IModlistContext seen, string condition, string text) => text.Length > 0 && condition switch
    {
        HasItem => ForgeRecipes.HasItem(recipe, text, seen),
        HasPerkCondition => ForgeRecipes.HasPerkCondition(recipe, text, seen),
        HasKeyword => item.HasKeyword(text),
        NameContains => item.Name?.Contains(text, StringComparison.Ordinal) == true,
        EditorIdContains => item.EditorId?.Contains(text, StringComparison.Ordinal) == true,
        _ => false,
    };

    private static bool Scale(string text, ref double value)
    {
        if (!double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var by))
        {
            return false;
        }
        value *= by;
        return true;
    }
}
