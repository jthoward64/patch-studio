// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>The effect filters ingestibles, ingredients and scrolls share.</summary>
internal static class MagicItem
{
    public static (bool Given, RuleFilter? Group) Effects(SkyPatcherLineReader line) =>
        line.Listed("filterByMgefs") || line.Listed("filterByMgefsOr")
            ? (true, SkyPatcherLineReader.All(line.ListFilter("filterByMgefs"), line.ListFilter("filterByMgefsOr")))
            : (false, null);

    public static readonly string[] EffectActions = ["mgefsToRemove", "mgefsToAdd", "mgefsToChange", "mgefsToChangeAdd", "mgefsToChangeFirst", "mgefsToChangeDamageHealthEffects"];
}
