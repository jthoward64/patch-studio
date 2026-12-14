// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Noggog;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class ReferenceIndexTests
{
    private static readonly ModKey Base = ModKey.FromFileName("Base.esm");
    private static readonly ModKey Patch = ModKey.FromFileName("Patch.esp");

    [Fact]
    public void IndexesEachPlacedReferenceByTheBaseItsWinningPluginGivesWithItsCellAndOverrides()
    {
        using var tree = new TempTree();
        var ids = Modlist(tree, out var data);

        var index = ReferenceIndex.Build(data);

        index.Count.ShouldBe(4);
        index.Of(ids.Chair).Select(r => r.Reference).ShouldBe([ids.InsideChair], ignoreOrder: true);
        index.Of(ids.Bench).Select(r => (r.Reference, r.Cell)).ShouldBe([(ids.OutsideBench, ids.Field), (ids.MovedChair, ids.Inn)], ignoreOrder: true);
        index.Of(ids.Guard).ShouldHaveSingleItem().Kind.ShouldBe(PlacedKinds.Npc);
        index.Find(ids.MovedChair).ShouldNotBeNull().Overrides.ShouldBe([Base, Patch]);
        index.Find(ids.InsideChair).ShouldNotBeNull().Overrides.ShouldBe([Base]);
        index.Find(ids.Chair).ShouldBeNull();
        index.Unreadable.ShouldBeEmpty();
    }

    [Fact]
    public void AKeptIndexIsReadWhileThePluginsAreAsTheyWereAndBuiltAgainOnceOneChanges()
    {
        using var tree = new TempTree();
        var ids = Modlist(tree, out var data);
        var cache = tree.Path("cache/references.bin");
        var plugin = tree.Path($"{TestAmethyst.Skyrim}/profiles/P/mods/Patch/Patch.esp");

        var built = ReferenceIndexCache.Get(data, cache);
        File.Exists(cache).ShouldBeTrue();
        // the same size and time: the kept index is read, which reading the plugin now could not give
        var time = File.GetLastWriteTimeUtc(plugin);
        File.WriteAllBytes(plugin, new byte[new FileInfo(plugin).Length]);
        File.SetLastWriteTimeUtc(plugin, time);
        var kept = ReferenceIndexCache.Get(data, cache);
        File.SetLastWriteTimeUtc(plugin, time.AddSeconds(1));
        var rebuilt = ReferenceIndexCache.Get(data, cache);

        kept.Count.ShouldBe(built.Count);
        kept.Unreadable.ShouldBeEmpty();
        var moved = kept.Find(ids.MovedChair).ShouldNotBeNull();
        (moved.Base, moved.Cell, moved.Kind).ShouldBe((ids.Bench, ids.Inn, PlacedKinds.ObjectReference));
        moved.Overrides.ShouldBe([Base, Patch]);
        kept.Of(ids.Bench).Select(r => (r.Reference, r.Cell)).ShouldBe(built.Of(ids.Bench).Select(r => (r.Reference, r.Cell)), ignoreOrder: true);
        kept.WorldspaceOf(ids.Field).ShouldBe(built.WorldspaceOf(ids.Field));
        rebuilt.Unreadable.ShouldHaveSingleItem().Plugin.ShouldBe(Patch);
    }

    [Fact]
    public async Task AProjectSwapsAReferencesBaseAndDisablesAnotherFoundThroughTheIndexAndExportsBoth()
    {
        using var tree = new TempTree();
        var ids = Modlist(tree, out var data);
        var session = new ProjectSession(data, new Project(Guid.Empty, []), []);

        (await session.ReferencesOf([ids.Chair])).Select(r => r.Reference).ShouldBe([ids.InsideChair]);
        var replay = session.Do(
        [
            new AddRule(new Edit(ids.InsideChair, new SetLink(RecordLink.BaseObject, ids.Bench))),
            new AddRule(new Edit(ids.Sentry, new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true))),
        ]);
        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Refs", zip: false);

        replay.Problems.ShouldBeEmpty();
        result.Problems.ShouldBeEmpty();
        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Refs.esp"), SkyrimRelease.SkyrimSE);
        patch.EnumerateMajorRecords<IPlacedObjectGetter>().ShouldHaveSingleItem().Base.FormKey.ShouldBe(ids.Bench);
        var sentry = patch.EnumerateMajorRecords<IPlacedNpcGetter>().ShouldHaveSingleItem();
        (sentry.FormKey, sentry.MajorRecordFlagsRaw & 0x800).ShouldBe((ids.Sentry, 0x800));
        patch.EnumerateMajorRecords<ICellGetter>().ShouldHaveSingleItem().FormKey.ShouldBe(ids.Inn);
    }

    [Fact]
    public void TellsTheCellAReferenceIsPlacedInAndAnExteriorCellsWorldspace()
    {
        using var tree = new TempTree();
        var ids = Modlist(tree, out var data);
        var modlist = new ProjectSession(data, new Project(Guid.Empty, []), []).Modlist;

        modlist.Placement(ids.InsideChair).ShouldBe(new ReferencePlacement(ids.Inn, null));
        modlist.Placement(ids.OutsideBench).ShouldBe(new ReferencePlacement(ids.Field, ids.World));
        modlist.Placement(ids.Chair).ShouldBeNull();
    }

    [Fact]
    public void AProjectMovesTurnsAndScalesAReferenceAndExportsIt()
    {
        using var tree = new TempTree();
        var ids = Modlist(tree, out var data);
        var session = new ProjectSession(data, new Project(Guid.Empty, []), []);

        var replay = session.Do(
        [
            new AddRule(new Edit(ids.InsideChair, new SetField(RecordField.PositionX, 100))),
            new AddRule(new Edit(ids.InsideChair, new AddToField(RecordField.RotationZ, 1.5))),
            new AddRule(new Edit(ids.InsideChair, new SetField(RecordField.Scale, 2))),
        ]);
        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Refs", zip: false);

        replay.Problems.ShouldBeEmpty();
        result.Problems.ShouldBeEmpty();
        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Refs.esp"), SkyrimRelease.SkyrimSE);
        var chair = patch.EnumerateMajorRecords<IPlacedObjectGetter>().ShouldHaveSingleItem();
        chair.FormKey.ShouldBe(ids.InsideChair);
        (chair.Placement!.Position.X, chair.Placement.Position.Y, chair.Placement.Rotation.Z, chair.Scale).ShouldBe((100f, 0f, 1.5f, 2f));
    }

    internal sealed record Ids(FormKey Chair, FormKey Bench, FormKey Guard, FormKey Inn, FormKey Field, FormKey InsideChair, FormKey MovedChair, FormKey OutsideBench, FormKey Sentry, FormKey World);

    // Base.esm: an inn with two chairs and a guard, a field with a bench; Patch.esp turns one of the chairs into a bench
    internal static Ids Modlist(TempTree tree, out GameData data)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(Base, SkyrimRelease.SkyrimSE);
        var chair = master.Furniture.AddNew("Chair");
        var bench = master.Furniture.AddNew("Bench");
        var guard = master.Npcs.AddNew("Guard");
        var inn = new Cell(master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { EditorID = "Inn", Flags = Cell.Flag.IsInteriorCell };
        var insideChair = new PlacedObject(master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { Base = new FormLinkNullable<IPlaceableObjectGetter>(chair.FormKey) };
        var movedChair = new PlacedObject(master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { Base = new FormLinkNullable<IPlaceableObjectGetter>(chair.FormKey) };
        var sentry = new PlacedNpc(master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { Base = new FormLinkNullable<INpcGetter>(guard.FormKey) };
        inn.Temporary.AddRange([insideChair, movedChair]);
        inn.Persistent.Add(sentry);
        master.Cells.Records.Add(new CellBlock
        {
            BlockNumber = 0,
            GroupType = GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new CellSubBlock { BlockNumber = 0, GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [inn] }],
        });
        var world = master.Worldspaces.AddNew("World");
        var field = new Cell(master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { EditorID = "Field", Grid = new CellGrid { Point = new P2Int(1, 1) } };
        var outsideBench = new PlacedObject(master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { Base = new FormLinkNullable<IPlaceableObjectGetter>(bench.FormKey) };
        field.Temporary.Add(outsideBench);
        world.SubCells.Add(new WorldspaceBlock
        {
            BlockNumberX = 0,
            BlockNumberY = 0,
            GroupType = GroupTypeEnum.ExteriorCellBlock,
            Items = [new WorldspaceSubBlock { BlockNumberX = 0, BlockNumberY = 0, GroupType = GroupTypeEnum.ExteriorCellSubBlock, Items = [field] }],
        });
        Write(tree, master, $"{mods}/Base/Base.esm");
        var patch = new SkyrimMod(Patch, SkyrimRelease.SkyrimSE);
        var cache = master.ToImmutableLinkCache();
        cache.ResolveContext<IPlacedObject, IPlacedObjectGetter>(movedChair.FormKey).GetOrAddAsOverride(patch).Base.SetTo(bench.FormKey);
        Write(tree, patch, $"{mods}/Patch/Patch.esp");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Patch.esp\n");
        data = GameData.Load(TestAmethyst.Profile(tree, "+Patch\n+Base\n"));
        return new Ids(chair.FormKey, bench.FormKey, guard.FormKey, inn.FormKey, field.FormKey, insideChair.FormKey, movedChair.FormKey, outsideBench.FormKey, sentry.FormKey, world.FormKey);
    }

    private static void Write(TempTree tree, SkyrimMod mod, string path)
    {
        tree.Dir(Path.GetDirectoryName(path)!);
        mod.WriteToBinary(tree.Path(path));
    }
}
