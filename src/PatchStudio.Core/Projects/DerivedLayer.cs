// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>A generated layer whose content is worked out from the load order's own records.</summary>
public enum DerivedLayer
{
    /// <summary>Leveled lists, containers and NPC inventories two or more plugins override, merged as Wrye Bash does.</summary>
    MergedLists,

    /// <summary>Fields a winning override puts back to the base game's value, given again the value a lower plugin set.</summary>
    RestoredFields,
}
