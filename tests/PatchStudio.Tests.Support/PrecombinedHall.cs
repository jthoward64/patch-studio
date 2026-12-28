// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Noggog;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Tests.Support;

/// <summary>A Fallout 4 modlist whose one cell, a hall, has barrels in a precombined mesh.</summary>
/// <param name="Data">The modlist: Base.esm over First.esm, and Annex.esp when asked for.</param>
/// <param name="Barrel">The barrels' base object.</param>
/// <param name="Crate">Another base object.</param>
/// <param name="Baked">Four barrels in the mesh, dated before it.</param>
/// <param name="Newer">A barrel in the mesh, dated after it.</param>
/// <param name="Undated">A barrel in the mesh without a date.</param>
/// <param name="Loose">A barrel in no mesh.</param>
/// <param name="Annexed">A barrel Annex.esp adds to the hall and its mesh, dated after it; null without the plugin.</param>
public sealed record PrecombinedHall(GameData Data, FormKey Barrel, FormKey Crate, IReadOnlyList<FormKey> Baked, FormKey Newer, FormKey Undated, FormKey Loose, FormKey? Annexed)
{
    public const ushort Combined = (15 << 9) | (9 << 5) | 4;
    public const ushort Previs = Combined + 1;

    // the date is the low half; the high half names who last saved the record
    public const uint Placed = 0x0102_0000 | (14 << 9) | (3 << 5) | 2;
    public const uint Mesh = 0x3AC744D6;

    public static readonly ModKey Base = ModKey.FromFileName("Base.esm");

    /// <summary>The references in the mesh, in the cell's order.</summary>
    public IReadOnlyList<FormKey> InMesh => [.. Baked, Newer, Undated];

    /// <param name="tree">Where the game's folder is made.</param>
    /// <param name="annex">Whether a plugin adds a barrel to the hall and builds its mesh again.</param>
    public static PrecombinedHall In(TempTree tree, bool annex = false)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var first = new Fallout4Mod(ModKey.FromFileName("First.esm"), Fallout4Release.Fallout4);
        var faction = first.Factions.AddNew("Settlers");
        var master = new Fallout4Mod(Base, Fallout4Release.Fallout4);
        master.FormLists.AddNew("Needed").Items.Add(faction);
        var (barrel, crate) = (master.Statics.AddNew("Barrel"), master.Statics.AddNew("Crate"));
        PlacedObject Barrel(Fallout4Mod mod, float x, uint version) =>
            new(mod) { Base = barrel.ToNullableLink<IPlaceableObjectGetter>(), Position = new P3Float(x, 0, 0), VersionControl = version };
        const uint after = (Placed & 0xFFFF_0000) | (Combined + 1);
        PlacedObject[] baked = [.. Enumerable.Range(1, 4).Select(x => Barrel(master, x, Placed))];
        var (newer, undated, loose) = (Barrel(master, 5, after), Barrel(master, 6, Placed & 0xFFFF_0000), Barrel(master, 7, Placed));
        var hall = new Cell(master)
        {
            EditorID = "Hall",
            Flags = Cell.Flag.IsInteriorCell,
            PreCombinedFilesTimestamp = Combined,
            PreVisFilesTimestamp = Previs,
            CombinedMeshes = [Mesh],
            CombinedMeshReferences = [.. baked.Append(newer).Append(undated).Select(InTheMesh)],
            PhysicsReferences = [baked[0].ToLink<IPlacedThingGetter>()],
        };
        Add(master, hall, [.. baked, newer, undated, loose]);
        tree.Dir("game/Data");
        first.WriteToBinary(tree.Path("game/Data/First.esm"));
        master.WriteToBinary(tree.Path("game/Data/Base.esm"));
        PlacedObject? annexed = null;
        if (annex)
        {
            var plugin = new Fallout4Mod(ModKey.FromFileName("Annex.esp"), Fallout4Release.Fallout4);
            annexed = Barrel(plugin, 8, after);
            var copy = hall.DeepCopy();
            copy.Temporary.Clear();
            copy.CombinedMeshReferences!.Add(InTheMesh(annexed));
            Add(plugin, copy, [annexed]);
            plugin.WriteToBinary(tree.Path("game/Data/Annex.esp"));
        }
        tree.File("plugins.txt", "*First.esm\n*Base.esm\n" + (annex ? "*Annex.esp\n" : ""));
        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt")));
        return new PrecombinedHall(data, barrel.FormKey, crate.FormKey, [.. baked.Select(b => b.FormKey)], newer.FormKey, undated.FormKey, loose.FormKey, annexed?.FormKey);
    }

    private static CellCombinedMeshReference InTheMesh(PlacedObject placed)
    {
        var reference = new CellCombinedMeshReference { CombinedMesh = Mesh };
        reference.Reference.SetTo(placed.FormKey);
        return reference;
    }

    private static void Add(Fallout4Mod mod, Cell cell, IEnumerable<PlacedObject> placed)
    {
        cell.Temporary.AddRange(placed);
        mod.Cells.Records.Add(new CellBlock
        {
            BlockNumber = 0,
            GroupType = GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new CellSubBlock { BlockNumber = 0, GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [cell] }],
        });
    }
}
