// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>Where a <see cref="Distribution"/> puts a record.</summary>
public enum DistributionPlace
{
    /// <summary>A group of NPCs: their inventory, or their factions, perks or spells.</summary>
    Npcs,

    /// <summary>An outfit, or a leveled list an outfit draws from, so NPCs wear it.</summary>
    Worn,

    /// <summary>A leveled list.</summary>
    LeveledList,

    /// <summary>A container.</summary>
    Container,

    /// <summary>A form list, as a form rather than an item.</summary>
    FormList,
}
