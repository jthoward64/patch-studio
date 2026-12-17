// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Tests.Export;

/// <summary>A plugin holding what Spriggit's rules for the game sort, leave out and keep in one file.</summary>
internal static class Fallout4Sample
{
    public static Fallout4Mod Mod(string name)
    {
        var mod = new Fallout4Mod(ModKey.FromFileName(name), Fallout4Release.Fallout4);
        var (first, second) = (mod.Factions.AddNew("First"), mod.Factions.AddNew("Second"));
        var npc = mod.Npcs.AddNew("Guard");
        npc.Factions.Add(new RankPlacement { Faction = second.ToLink<IFactionGetter>(), Rank = 1 });
        npc.Factions.Add(new RankPlacement { Faction = first.ToLink<IFactionGetter>(), Rank = 0 });
        mod.Armors.AddNew("Plate").Name = "Plate";
        var cell = new Cell(mod) { EditorID = "Hall", Flags = Cell.Flag.IsInteriorCell };
        cell.Persistent.Add(new PlacedNpc(mod) { Base = npc.ToNullableLink<INpcGetter>() });
        mod.Cells.Records.Add(new CellBlock
        {
            BlockNumber = 1,
            SubBlocks = { new CellSubBlock { BlockNumber = 2, Cells = { cell } } },
        });
        return mod;
    }
}
