// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Tests.Export;

/// <summary>A plugin holding what Spriggit's rules for the game sort, leave out and keep in one file.</summary>
internal static class SkyrimSample
{
    public static SkyrimMod Mod(string name)
    {
        var mod = new SkyrimMod(ModKey.FromFileName(name), SkyrimRelease.SkyrimSE);
        var (first, second) = (mod.Factions.AddNew("First"), mod.Factions.AddNew("Second"));
        var (sword, plate) = (mod.Weapons.AddNew("Sword"), mod.Armors.AddNew("Plate"));
        plate.Name = "Plate";
        plate.VirtualMachineAdapter = new VirtualMachineAdapter
        {
            Scripts =
            {
                new ScriptEntry { Name = "Zed", Properties = { new ScriptIntProperty { Name = "Two", Data = 2 }, new ScriptIntProperty { Name = "One", Data = 1 } } },
                new ScriptEntry { Name = "Alpha" },
            },
        };
        var npc = mod.Npcs.AddNew("Guard");
        npc.PlayerSkills = new PlayerSkills { Health = 50 };
        npc.Factions.Add(new RankPlacement { Faction = second.ToLink<IFactionGetter>(), Rank = 1 });
        npc.Factions.Add(new RankPlacement { Faction = first.ToLink<IFactionGetter>(), Rank = 0 });
        npc.Items =
        [
            new ContainerEntry { Item = new ContainerItem { Item = plate.ToLink<IItemGetter>(), Count = 1 } },
            new ContainerEntry { Item = new ContainerItem { Item = sword.ToLink<IItemGetter>(), Count = 2 } },
        ];
        var perk = mod.Perks.AddNew("Trained");
        perk.Conditions.Add(new ConditionFloat { ComparisonValue = 1, Data = new GetLevelConditionData() });
        var cell = new Cell(mod) { EditorID = "Hall", Flags = Cell.Flag.IsInteriorCell };
        cell.Temporary.Add(new PlacedObject(mod) { Base = plate.ToNullableLink<IPlaceableObjectGetter>() });
        cell.Persistent.Add(new PlacedNpc(mod) { Base = npc.ToNullableLink<INpcGetter>() });
        mod.Cells.Records.Add(new CellBlock { BlockNumber = 1, SubBlocks = { new CellSubBlock { BlockNumber = 2, Cells = { cell } } } });
        return mod;
    }
}
