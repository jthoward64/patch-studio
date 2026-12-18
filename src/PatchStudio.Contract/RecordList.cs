// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>A list of forms a record holds, which <see cref="IRecordContext.Entries"/> reads.</summary>
public enum RecordList
{
    /// <summary>The factions an NPC is in.</summary>
    Factions,

    /// <summary>The spells, leveled spells and shouts an NPC or race has.</summary>
    Spells,

    /// <summary>The perks an NPC has.</summary>
    Perks,

    /// <summary>An NPC's AI packages.</summary>
    Packages,

    /// <summary>The regions a cell is in.</summary>
    Regions,

    /// <summary>The category keywords a Fallout 4 recipe is filed under in the workbench menu.</summary>
    Categories,

    /// <summary>The magic effects a spell's, scroll's, enchantment's, ingestible's or ingredient's effects are of; read only, changed through its effects.</summary>
    Effects,

    /// <summary>The armor addons an armor draws its models from; read only.</summary>
    ArmorAddons,

    /// <summary>The races an armor addon is for besides its own.</summary>
    Races,
}
