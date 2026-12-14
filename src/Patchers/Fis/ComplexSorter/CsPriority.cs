// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>Where a rule section runs among the others, earliest first, as <c>CustomRuleSets._ruleSetPriorities</c> ranks them.</summary>
internal enum CsPriority
{
    /// <summary>The user's own rules for one mod's items, in Complex Sorter's <c>Rules (User)/&lt;mod&gt;.ini</c>.</summary>
    UserMod = 1,

    BeforeAll,

    /// <summary>A plugin's rules for one mod's items.</summary>
    Mod,

    /// <summary>A mod's own rule file, <c>Rules (Mods)/&lt;mod&gt;.ini</c>.</summary>
    ModRules,

    /// <summary>The user's own rules, in Complex Sorter's <c>Rules (User)/rules-processing.ini</c>.</summary>
    User,

    Main,

    /// <summary>Run after a tag is found, and may change it.</summary>
    AfterMatch,
}
