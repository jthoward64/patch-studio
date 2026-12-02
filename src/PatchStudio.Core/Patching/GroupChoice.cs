// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>What a Recipe run does with a Trait group's Traits on records that already have some.</summary>
public enum GroupChoice
{
    /// <summary>Suggests more alongside them.</summary>
    Merge,

    /// <summary>Suggests none of the group for a record having any.</summary>
    Skip,

    /// <summary>Takes the Recipes' Traits of the group off and applies what they suggest afresh.</summary>
    Replace,
}
