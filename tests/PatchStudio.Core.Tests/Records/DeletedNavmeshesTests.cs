// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class DeletedNavmeshesTests
{
    [Fact]
    public void ANavmeshLeftDeletedNamesTheIndexTheNavmeshesAndTheDoorsStillPointingAtIt()
    {
        using var hall = new Hall();

        var found = hall.Found(("Mod.esp", true)).ShouldHaveSingleItem();

        (found.Plugin.FileName.String, found.Navmesh).ShouldBe(("Mod.esp", hall.Floor.FormKey));
        found.NamedBy.ShouldBe(
        [
            new RecordSubject(hall.Index.FormKey, "NavigationMeshInfoMap"),
            new RecordSubject(hall.Stairs.FormKey, "NavigationMesh"),
            new RecordSubject(hall.Door.FormKey, "PlacedObject"),
        ], ignoreOrder: true);
    }

    [Fact]
    public void OneALaterPluginBringsBackIsLeftOutAndOneDeletedTwiceIsTheLastPlugins()
    {
        using var hall = new Hall();

        hall.Found(("Mod.esp", true), ("Fix.esp", false)).ShouldBeEmpty();
        hall.Found(("Mod.esp", true), ("Too.esp", true)).ShouldHaveSingleItem().Plugin.FileName.String.ShouldBe("Too.esp");
    }

    [Fact]
    public void OneTheGamesOwnPluginDeletesIsLeftOut()
    {
        using var hall = new Hall();

        hall.Found(("DLCCoast.esm", true)).ShouldBeEmpty();
    }

    // Fallout4.esm's hall: a floor navmesh that the index, the stairs' navmesh and a door point at
    private sealed class Hall : IDisposable
    {
        private readonly TempTree _tree = new();
        private readonly Fallout4Mod _master = new(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        private readonly Cell _cell;

        public Hall()
        {
            _cell = new Cell(_master) { EditorID = "Hall", Flags = Cell.Flag.IsInteriorCell };
            Floor = new NavigationMesh(_master) { NavmeshGeometry = Geometry() };
            Stairs = new NavigationMesh(_master) { NavmeshGeometry = Geometry() };
            Stairs.NavmeshGeometry.EdgeLinks.Add(new EdgeLink { Mesh = Floor.ToLink<INavigationMeshGetter>() });
            Door = new PlacedObject(_master) { NavigationDoorLink = new NavigationDoorLink { NavMesh = Floor.ToLink<INavigationMeshGetter>() } };
            _cell.NavigationMeshes.AddRange([Floor, Stairs]);
            _cell.Temporary.Add(Door);
            Add(_master, _cell);
            Index = _master.NavigationMeshInfoMaps.AddNew();
            Index.MapInfos.Add(new NavigationMapInfo { NavigationMesh = Floor.ToLink<INavigationMeshGetter>(), Parent = new NavigationMapInfoCellParent { Cell = _cell.ToLink<ICellGetter>() } });
            _tree.Dir("game/Data");
            _master.WriteToBinary(_tree.Path("game/Data/Fallout4.esm"));
        }

        public NavigationMesh Floor { get; }

        public NavigationMesh Stairs { get; }

        public PlacedObject Door { get; }

        public NavigationMeshInfoMap Index { get; }

        public IReadOnlyList<DeletedNavmesh> Found(params (string Name, bool Deleted)[] plugins)
        {
            foreach (var (name, deleted) in plugins)
            {
                var mod = new Fallout4Mod(ModKey.FromFileName(name), Fallout4Release.Fallout4);
                var cell = new Cell(_cell.FormKey, Fallout4Release.Fallout4) { Flags = _cell.Flags };
                cell.NavigationMeshes.Add(new NavigationMesh(Floor.FormKey, Fallout4Release.Fallout4) { IsDeleted = deleted, NavmeshGeometry = deleted ? null : Geometry() });
                Add(mod, cell);
                mod.WriteToBinary(_tree.Path($"game/Data/{name}"));
            }
            _tree.File("plugins.txt", string.Concat(plugins.Select(p => $"*{p.Name}\n")));
            var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, _tree.Path("game"), _tree.Path("plugins.txt")));
            var records = new RecordResolver(data, RecordKinds.For(GameRelease.Fallout4));
            var deletions = PluginRecordWalk.Of(data, [.. records.Kinds, .. records.PlacedKinds]).Deleted;
            deletions.Count.ShouldBe(plugins.Count(p => p.Deleted));
            return DeletedNavmeshes.Of(records, deletions);
        }

        public void Dispose() => _tree.Dispose();

        private NavmeshGeometry Geometry() => new() { Parent = new CellNavmeshParent { Parent = _cell.ToLink<ICellGetter>() } };

        private static void Add(Fallout4Mod mod, Cell cell) =>
            mod.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [cell] }] });
    }
}
