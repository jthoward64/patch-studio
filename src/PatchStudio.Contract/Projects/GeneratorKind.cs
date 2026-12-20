// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Projects;

/// <summary>What made a generated layer.</summary>
public enum GeneratorKind
{
    /// <summary>A Recipe run.</summary>
    Recipes,

    /// <summary>A Synthesis patcher.</summary>
    Synthesis,

    /// <summary>A program outside PatchStudio, as <see cref="ToolKind"/> says which.</summary>
    Tool,

    /// <summary>An import of what mods keep in the modlist.</summary>
    Import,

    /// <summary>The faces an NPC Appearance layer gives.</summary>
    NpcAppearance,

    /// <summary>Leveled lists, containers and NPC inventories merged over the plugins that override them.</summary>
    MergedLists,

    /// <summary>Fields a winning override puts back to the base game's value, given again the value a lower plugin set.</summary>
    RestoredFields,
}
