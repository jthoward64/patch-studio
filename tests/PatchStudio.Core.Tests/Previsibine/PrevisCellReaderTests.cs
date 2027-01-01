// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Noggog;
using PatchStudio.Previsibine;
using Shouldly;

namespace PatchStudio.Core.Tests.Previsibine;

/// <summary>Cells read from plugins for previsibine.</summary>
public sealed class PrevisCellReaderTests
{
    private static readonly ModKey Patch = ModKey.FromFileName("Patch.esp");
    private readonly Fallout4Mod _master = new(ModKey.FromFileName("Master.esm"), Fallout4Release.Fallout4);
    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Mod.esp"), Fallout4Release.Fallout4);

    [Fact]
    public void EachReferenceIsItsLastPluginsNumberedByThatPluginsPlaceInTheMasters()
    {
        var wall = Static(_master, "Wall.nif");
        var cell = Interior(_master);
        var moved = Place(_master, cell, wall, new P3Float(1, 2, 3));
        var kept = Place(_master, cell, wall, new P3Float(4, 5, 6));
        var over = Override(_mod, cell);
        over.Temporary.Add(new PlacedObject(moved.FormKey, Fallout4Release.Fallout4) { Base = wall.ToNullableLink(), Position = new P3Float(7, 8, 9) });
        var added = Place(_mod, over, wall, new P3Float(0, 0, 0));

        var read = Reader().Read(cell.FormKey, precombine: true, previs: true, Masters);

        read.FormId.ShouldBe(cell.FormKey.ID);
        read.Plugin.ShouldBe("Master.esm");
        read.Exterior.ShouldBeNull();
        read.Refs.Select(r => (r.FormId, r.Position.X)).ShouldBe([(moved.FormKey.ID, 7f), (kept.FormKey.ID, 4f), ((1u << 24) | added.FormKey.ID, 0f)]);
        (read.Precombine, read.Previs).ShouldBe((true, true));
    }

    [Fact]
    public void ACellsPluginsAreItsOwnItsWorldspacesAndThoseOfWhatItAndItsFieldsName()
    {
        var world = Worldspace(_master);
        var cell = Exterior(_master, world, 0, 0);
        var over = new Cell(cell.FormKey, Fallout4Release.Fallout4) { Grid = new CellGrid { Point = new P2Int(0, 0) } };
        _mod.Worldspaces.Add(new Worldspace(world.FormKey, Fallout4Release.Fallout4) { SubCells = [new WorldspaceBlock { Items = [new WorldspaceSubBlock { Items = [over] }] }] });
        Place(_mod, over, Static(_master, "Wall.nif"), new P3Float(0, 0, 0));
        var water = ModKey.FromFileName("Water.esm");
        over.Water.SetTo(new FormKey(water, 0x800));

        Reader().Names(cell.FormKey).All.ShouldBe([_master.ModKey, _mod.ModKey, water], ignoreOrder: true);
    }

    [Fact]
    public void ACellListsPhysicsReferencesWhenOnlyAnEarlierPluginsVersionDoes()
    {
        var (listed, bare) = (Interior(_master), Interior(_master));
        listed.PhysicsReferences = [Place(_master, listed, Static(_master, "Wall.nif"), new P3Float(0, 0, 0)).ToLink<IPlacedThingGetter>()];
        Override(_mod, listed).PhysicsReferences = [];
        Override(_mod, bare).PhysicsReferences = [];
        var reader = Reader();

        (reader.ListsPhysics(listed.FormKey), reader.ListsPhysics(bare.FormKey)).ShouldBe((true, false));
    }

    [Fact]
    public void AReferenceOfAPluginWithoutANumberIsUnnamedAndACellOfOneIsRefused()
    {
        var cell = Interior(_master);
        var placed = Place(_mod, Override(_mod, cell), Static(_master, "Wall.nif"), new P3Float(0, 0, 0));
        var own = Interior(_mod);
        var numbers = new PrevisNumbers([_master.ModKey, Patch]);

        Reader().Read(cell.FormKey, precombine: false, previs: false, numbers).Refs.Single().FormId.ShouldBe(0xFF00_0000 | placed.FormKey.ID);
        Should.Throw<ArgumentException>(() => Reader().Read(own.FormKey, precombine: false, previs: false, numbers)).Message.ShouldContain("Mod.esp");
    }

    [Fact]
    public void OnlyPluginsOfFormsARunCanWriteNeedNumbers()
    {
        var keyword = new Keyword(_mod);
        _mod.Keywords.Add(keyword);
        var chair = new Furniture(_master) { Model = new Model { File = "Chair.nif" } };
        _master.Furniture.Add(chair);
        var wall = Static(_master, "Wall.nif");
        var (furnished, built) = (Interior(_master), Interior(_master));
        Place(_mod, Override(_mod, furnished), chair, new P3Float(0, 0, 0));
        var linked = Place(_master, furnished, wall, new P3Float(0, 0, 0));
        linked.LinkedReferences.Add(new LinkedReferences { KeywordOrReference = keyword.ToLink<IKeywordLinkedReferenceGetter>(), Reference = linked.ToLink<IPlacedGetter>() });
        Place(_mod, Override(_mod, built), wall, new P3Float(0, 0, 0));
        var reader = Reader();

        var (apart, combined) = (reader.Names(furnished.FormKey), reader.Names(built.FormKey));

        apart.All.ShouldBe([_master.ModKey, _mod.ModKey], ignoreOrder: true);
        (apart.Written.Single(), apart.Combined.Count).ShouldBe((_master.ModKey, 0));
        (combined.Written.Single(), combined.Combined.Single()).ShouldBe((_master.ModKey, _mod.ModKey));
    }

    [Fact]
    public void AReferenceIsOnlyInTheCellItsLastPluginPutsItIn()
    {
        var wall = Static(_master, "Wall.nif");
        var (from, to) = (Interior(_master), Interior(_master));
        var moved = Place(_master, from, wall, new P3Float(0, 0, 0));
        var world = Worldspace(_master);
        var (near, far) = (Exterior(_master, world, 0, 0), Exterior(_master, world, 1, 0));
        world.TopCell = new Cell(_master);
        var walked = Place(_master, world.TopCell, wall, new P3Float(10, 10, 0), persistent: true);
        Override(_mod, to).Temporary.Add(new PlacedObject(moved.FormKey, Fallout4Release.Fallout4) { Base = wall.ToNullableLink() });
        var top = new Cell(world.TopCell.FormKey, Fallout4Release.Fallout4);
        top.Persistent.Add(new PlacedObject(walked.FormKey, Fallout4Release.Fallout4) { Base = wall.ToNullableLink(), Position = new P3Float(4096 + 10, 10, 0) });
        _mod.Worldspaces.Add(new Worldspace(world.FormKey, Fallout4Release.Fallout4) { TopCell = top });
        var reader = Reader();

        IEnumerable<uint> Refs(Cell cell) => reader.Read(cell.FormKey, precombine: true, previs: true, Masters).Refs.Select(r => r.FormId);

        Refs(from).ShouldBeEmpty();
        Refs(to).ShouldBe([moved.FormKey.ID]);
        Refs(near).ShouldBeEmpty();
        Refs(far).ShouldBe([walked.FormKey.ID]);
    }

    [Fact]
    public void APartialVersionOfACellAddsItsReferencesAndNoneOfItsFields()
    {
        var world = Worldspace(_master);
        var cell = Exterior(_master, world, 3, 4);
        cell.CombinedMeshes = [0xABCD];
        var over = new Cell(cell.FormKey, Fallout4Release.Fallout4) { MajorRecordFlagsRaw = 0x4000 };
        _mod.Worldspaces.Add(new Worldspace(world.FormKey, Fallout4Release.Fallout4) { SubCells = [new WorldspaceBlock { Items = [new WorldspaceSubBlock { Items = [over] }] }] });
        var added = Place(_mod, over, Static(_master, "Wall.nif"), new P3Float(0, 0, 0));

        var read = Reader().Read(cell.FormKey, precombine: true, previs: true, Masters);

        (read.Exterior!.X, read.Exterior.Y).ShouldBe((3, 4));
        read.Combined.ShouldBe([0xABCDu]);
        read.Refs.Select(r => r.FormId).ShouldBe([(1u << 24) | added.FormKey.ID]);
        CellPlaces.Of(Mods, Mods.ToImmutableLinkCache()).Places[cell.FormKey].ShouldBe(new PrevisPlace(world.FormKey, 3, 4));
    }

    [Fact]
    public void ADeletedRoomMarkerIsNoRoom()
    {
        var room = Static(_master, "Room.nif");
        room.EditorID = "RoomMarker";
        var cell = Interior(_master);
        PlacedObject Marker()
        {
            var marker = Place(_master, cell, room, new P3Float(0, 0, 0));
            marker.Primitive = new PlacedPrimitive { Bounds = new P3Float(2, 2, 2) };
            return marker;
        }
        var kept = Marker();
        Marker().IsDeleted = true;

        Reader().Read(cell.FormKey, precombine: true, previs: true, Masters).Markers.Select(m => m.FormId).ShouldBe([kept.FormKey.ID]);
    }

    [Fact]
    public void ListedPhysicsReferencesAreThoseOfTheCellFoundByTheirLowBytesWhenThePluginIsNotTheirs()
    {
        var wall = Static(_master, "Wall.nif");
        var cell = Interior(_master);
        var (listed, byLoadOrder) = (Place(_master, cell, wall, new P3Float(0, 0, 0)), Place(_master, cell, wall, new P3Float(1, 0, 0)));
        cell.PhysicsReferences =
        [
            listed.ToLink<IPlacedThingGetter>(), new FormLink<IPlacedThingGetter>(new FormKey(_mod.ModKey, byLoadOrder.FormKey.ID)),
            new FormLink<IPlacedThingGetter>(new FormKey(_master.ModKey, 0xABCDE)), new FormLink<IPlacedThingGetter>(FormKey.Null),
        ];

        Reader().Read(cell.FormKey, precombine: true, previs: true, Masters).Physics.ShouldBe([listed.FormKey.ID, byLoadOrder.FormKey.ID]);
    }

    [Fact]
    public void DeletedCellsAreNoneAndThoseTheGameUsesNoOrFewerFilesOfAreKnown()
    {
        var light = new Fallout4Mod(ModKey.FromFileName("Small.esl"), Fallout4Release.Fallout4);
        var (gone, dark, small, plain) = (Interior(_master), Interior(_master), Interior(light), Interior(_master));
        Override(_mod, gone).IsDeleted = true;
        Override(_mod, dark).MajorRecordFlagsRaw = 0x80;
        IReadOnlyList<IFallout4ModGetter> mods = [_master, light, _mod];

        var cells = CellPlaces.Of(mods, mods.ToImmutableLinkCache());

        cells.Places.Keys.ShouldBe([dark.FormKey, small.FormKey, plain.FormKey], ignoreOrder: true);
        cells.Limits.ShouldBe(new Dictionary<FormKey, PrevisLimits> { [dark.FormKey] = PrevisLimits.NoPrevis, [small.FormKey] = PrevisLimits.Light }, ignoreOrder: true);
    }

    [Fact]
    public void APlaceHasOneCellTheLastAddedAndNeverThatOfTheWorldspacesPersistentReferences()
    {
        var world = Worldspace(_master);
        var (origin, crowded) = (Exterior(_master, world, 0, 0), Exterior(_master, world, 1, 0));
        world.TopCell = new Cell(_master) { Grid = new CellGrid { Point = new P2Int(0, 0) } };
        var over = new Worldspace(world.FormKey, Fallout4Release.Fallout4);
        _mod.Worldspaces.Add(over);
        var later = Exterior(_mod, over, 1, 0);

        var places = CellPlaces.Of(Mods, Mods.ToImmutableLinkCache()).Places;

        places.ShouldBe(new Dictionary<FormKey, PrevisPlace?> { [origin.FormKey] = new(world.FormKey, 0, 0), [later.FormKey] = new(world.FormKey, 1, 0) }, ignoreOrder: true);
        places.ShouldNotContainKey(crowded.FormKey);
    }

    [Fact]
    public void AReferencesOwnSwapWinsOverItsBasesAndLeafDefaultsFollowTheBaseKind()
    {
        var own = Swap(_master, ("a.bgsm", "b.bgsm", 0.5f), ("", "dropped.bgsm", null));
        var inherited = Swap(_master, ("c.bgsm", "d.bgsm", null));
        var stat = Static(_master, "Rock.nif");
        stat.Model!.MaterialSwap.SetTo(inherited.FormKey);
        stat.Model.ColorRemappingIndex = 0.25f;
        var swaying = Static(_master, "Tree.nif");
        (swaying.LeafAmplitude, swaying.LeafFrequency) = (2, 3);
        var group = new StaticCollection(_master) { Model = new Model { File = "Group.nif" } };
        _master.StaticCollections.Add(group);
        var chair = new Furniture(_master) { Model = new Model { File = "Chair.nif" } };
        _master.Furniture.Add(chair);
        var marker = new MiscItem(_master);
        _master.MiscItems.Add(marker);
        var cell = Interior(_master);
        var swapped = Place(_master, cell, stat, new P3Float(0, 0, 0));
        swapped.MaterialSwap.SetTo(own.FormKey);
        Place(_master, cell, stat, new P3Float(1, 0, 0));
        Place(_master, cell, swaying, new P3Float(2, 0, 0));
        Place(_master, cell, group, new P3Float(3, 0, 0));
        Place(_master, cell, chair, new P3Float(4, 0, 0));
        Place(_master, cell, marker, new P3Float(5, 0, 0));

        var refs = Reader().Read(cell.FormKey, precombine: true, previs: true, Masters).Refs;

        refs.Count.ShouldBe(5);
        refs[0].Swap.ShouldBe([new PrevisSubstitution("a.bgsm", "b.bgsm", 0.5f)]);
        refs[1].Swap.ShouldBe([new PrevisSubstitution("c.bgsm", "d.bgsm", null)]);
        (refs[1].Kind, refs[1].Model, refs[1].Remap, refs[1].Leaf).ShouldBe((PrevisBaseKind.Static, "Rock.nif", 0.25f, Vector2.One));
        refs[2].Leaf.ShouldBe(new Vector2(2, 3));
        (refs[3].Kind, refs[3].Leaf).ShouldBe((PrevisBaseKind.StaticCollection, null));
        (refs[4].Kind, refs[4].Leaf).ShouldBe((PrevisBaseKind.Furniture, Vector2.One));
    }

    [Fact]
    public void ACollectionsReferencesShareItsPartsAndOneWithAPartThatHasNoModelHasNone()
    {
        var swap = Swap(_master, ("a.bgsm", "b.bgsm", null));
        var plank = Static(_master, "Plank.nif");
        plank.Model!.MaterialSwap.SetTo(swap.FormKey);
        plank.Model.ColorRemappingIndex = 0.5f;
        var bare = new Static(_master);
        _master.Statics.Add(bare);
        StaticCollection Group(params Static[] parts)
        {
            var group = new StaticCollection(_master) { Model = new Model { File = "Group.nif" } };
            group.Parts.AddRange(parts.Select(p => new StaticPart
            {
                Static = p.ToNullableLink<IStaticTargetGetter>(),
                Placements = [new StaticPlacement { Position = new P3Float(1, 2, 3), Rotation = new P3Float(4, 5, 6), Scale = 2 }],
            }));
            _master.StaticCollections.Add(group);
            return group;
        }
        var (whole, broken) = (Group(plank), Group(plank, bare));
        var cell = Interior(_master);
        Place(_master, cell, whole, new P3Float(0, 0, 0));
        Place(_master, cell, whole, new P3Float(1, 0, 0));
        Place(_master, cell, broken, new P3Float(2, 0, 0));

        var refs = Reader().Read(cell.FormKey, precombine: true, previs: true, Masters).Refs;

        var part = refs[0].Parts.ShouldHaveSingleItem();
        (part.Model, part.Remap).ShouldBe(("Plank.nif", 0.5f));
        part.Swap.ShouldBe([new PrevisSubstitution("a.bgsm", "b.bgsm", null)]);
        part.Placements.ShouldBe([new PrevisPlacement(new Vector3(1, 2, 3), new Vector3(4, 5, 6), 2)]);
        refs[1].Parts.ShouldBeSameAs(refs[0].Parts);
        refs[2].Parts.ShouldBeEmpty();
    }

    [Fact]
    public void WhatKeepsAReferenceApartIsReadFromItsRecord()
    {
        var wall = Static(_master, "Wall.nif");
        var keyword = new Keyword(_master);
        _master.Keywords.Add(keyword);
        var cell = Interior(_master);
        var parent = Place(_master, cell, wall, new P3Float(0, 0, 0));
        var placed = Place(_master, cell, wall, new P3Float(0, 0, 0));
        placed.EnableParent = new EnableParent { Reference = parent.ToLink<IPlacedGetter>() };
        placed.VirtualMachineAdapter = new VirtualMachineAdapter();
        placed.LinkedReferences.Add(new LinkedReferences { KeywordOrReference = keyword.ToLink<IKeywordLinkedReferenceGetter>(), Reference = parent.ToLink<IPlacedGetter>() });
        placed.LinkedReferences.Add(new LinkedReferences { Reference = parent.ToLink<IPlacedGetter>() });
        placed.MajorRecordFlagsRaw = 0x800;

        var read = Reader().Read(cell.FormKey, precombine: false, previs: false, Masters).Refs[1];

        read.Facts.ShouldBe(PrevisFacts.EnableParent | PrevisFacts.Scripted);
        read.Linked.ShouldBe([keyword.FormKey.ID]);
        read.RefFlags.ShouldBe(0x800u);
    }

    [Fact]
    public void ALinkWithoutAKeywordCountsUnlessItLeadsToMereScenery()
    {
        var (wall, distant, marker, bare) = (Static(_master, "Wall.nif"), Static(_master, "Distant.nif"), Static(_master, "Marker.nif"), new Static(_master));
        distant.MajorRecordFlagsRaw = 0x80_8000;
        marker.MajorRecordFlagsRaw = 0x80_0000;
        _master.Statics.Add(bare);
        var world = Worldspace(_master);
        world.TopCell = new Cell(_master);
        var cell = Exterior(_master, world, 0, 0);
        var far = new P3Float(9 * 4096, 0, 0);
        PlacedObject To(Static of, Action<PlacedObject>? with = null)
        {
            var placed = Place(_master, world.TopCell!, of, far, persistent: true);
            with?.Invoke(placed);
            return placed;
        }
        var parent = To(wall);
        LinkedReferences Link(FormKey to) => new() { Reference = to.ToLink<IPlacedGetter>() };
        (string What, FormKey To, bool Counts)[] links =
        [
            ("static", To(wall).FormKey, false),
            ("distant model", To(distant).FormKey, false),
            ("static of the same cell", Place(_master, cell, wall, new P3Float(0, 0, 0)).FormKey, false),
            ("marker", To(marker).FormKey, true),
            ("no model", To(bare).FormKey, true),
            ("scripted", To(wall, p => p.VirtualMachineAdapter = new VirtualMachineAdapter()).FormKey, true),
            ("starts disabled", To(wall, p => p.MajorRecordFlagsRaw = 0x800).FormKey, true),
            ("deleted", To(wall, p => p.IsDeleted = true).FormKey, true),
            ("enable parent", To(wall, p => p.EnableParent = new EnableParent { Reference = parent.ToLink<IPlacedGetter>() }).FormKey, true),
            ("link of its own", To(wall, p => p.LinkedReferences.Add(Link(parent.FormKey))).FormKey, true),
            ("not there", new FormKey(_master.ModKey, 0xFFFFF), true),
        ];
        var from = links.ToDictionary(l => l.What, l =>
        {
            var placed = Place(_master, cell, wall, new P3Float(0, 0, 0));
            placed.LinkedReferences.Add(Link(l.To));
            return placed.FormKey.ID;
        });

        var refs = Reader().Read(cell.FormKey, precombine: true, previs: true, Masters).Refs.ToDictionary(r => r.FormId, r => r.Linked.Count > 0);

        links.Select(l => (l.What, refs[from[l.What]])).ShouldBe(links.Select(l => (l.What, l.Counts)));
    }

    [Fact]
    public void AReferencesOwnAlphaCutoffIsReadAndNoneIsNotZero()
    {
        var wall = Static(_master, "Wall.nif");
        var cell = Interior(_master);
        Place(_master, cell, wall, new P3Float(0, 0, 0)).Alpha = new Alpha { Cutoff = 0 };
        Place(_master, cell, wall, new P3Float(1, 0, 0)).Alpha = new Alpha { Cutoff = 200 };
        Place(_master, cell, wall, new P3Float(2, 0, 0));

        Reader().Read(cell.FormKey, precombine: true, previs: true, Masters).Refs.Select(r => r.AlphaCutoff).ShouldBe([(byte)0, (byte)200, null]);
    }

    [Fact]
    public void AnExteriorsThresholdIsTheHighestOfTheRegionsThatCoverIt()
    {
        var (world, other) = (Worldspace(_master), Worldspace(_master));
        Region Region(float? afterArea, float? afterData = null, Worldspace? of = null, bool area = true)
        {
            var region = new Region(_master);
            _master.Regions.Add(region);
            region.Worldspace.SetTo((of ?? world).FormKey);
            if (area)
            {
                region.RegionAreas.Add(new RegionArea { RegionPointListData = [new P2Float(0, 0)], Unknown = afterArea is { } a ? BitConverter.SingleToUInt32Bits(a) : null });
            }
            if (afterData is { } d)
            {
                region.Weather = new RegionWeather { OcclusionAccuracyDist = d };
            }
            return region;
        }
        var (near, far, data) = (Region(2048), Region(4096), Region(null, 3000));
        var (everywhere, lowered, gone) = (Region(1500), Region(4096), Region(4096));
        everywhere.Worldspace.Clear();
        var less = lowered.DeepCopy();
        less.RegionAreas[0].Unknown = BitConverter.SingleToUInt32Bits(1024);
        _mod.Regions.Add(less);
        _mod.Regions.Add(new Region(gone.FormKey, Fallout4Release.Fallout4) { IsDeleted = true });
        (Region[] Regions, float Threshold)[] cases =
        [
            ([], 768), ([near], 2048), ([near, far], 4096), ([data], 3000), ([everywhere], 1500), ([lowered], 1024), ([gone], 768),
            ([Region(100)], 768), ([Region(null)], 768), ([Region(4096, of: other)], 768), ([Region(null, 4096, area: false)], 768),
        ];
        var cells = cases.Select((c, i) =>
        {
            var cell = Exterior(_master, world, i, 0);
            cell.Regions = [.. c.Regions.Select(r => r.ToLink<IRegionGetter>())];
            return cell.FormKey;
        }).ToList();
        using var tree = new TempTree();
        var mods = new Fallout4Mod[] { _master, _mod }.Select(m =>
        {
            m.WriteToBinary(tree.Path(m.ModKey.FileName));
            return (IFallout4ModGetter)Fallout4Mod.CreateFromBinary(new ModPath(m.ModKey, tree.Path(m.ModKey.FileName)), Fallout4Release.Fallout4);
        }).ToList();

        foreach (var reader in new[] { Reader(), new PrevisCellReader(mods, mods.ToImmutableLinkCache()) })
        {
            cells.Select(c => reader.Read(c, precombine: true, previs: true, Masters).Exterior!.Threshold).ShouldBe(cases.Select(c => c.Threshold));
        }
    }

    [Fact]
    public void CellsWorldspacesAndLinkedKeywordsAreNumberedByTheirPluginsPlaceInTheMasters()
    {
        var keyword = new Keyword(_mod);
        _mod.Keywords.Add(keyword);
        var world = Worldspace(_mod);
        var cell = Exterior(_mod, world, 0, 0);
        var placed = Place(_mod, cell, Static(_master, "Wall.nif"), new P3Float(0, 0, 0));
        placed.LinkedReferences.Add(new LinkedReferences { KeywordOrReference = keyword.ToLink<IKeywordLinkedReferenceGetter>(), Reference = placed.ToLink<IPlacedGetter>() });

        var read = Reader().Read(cell.FormKey, precombine: true, previs: true, Masters);

        (read.FormId, read.Exterior!.WorldspaceId).ShouldBe(((1u << 24) | cell.FormKey.ID, (1u << 24) | world.FormKey.ID));
        read.Refs.Single().Linked.ShouldBe([(1u << 24) | keyword.FormKey.ID]);
        Reader().Names(cell.FormKey).All.ShouldBe([_mod.ModKey]);
    }

    [Fact]
    public void AReferenceNamesItsRoomAndADoorSaysWhetherItLeadsElsewhere()
    {
        var door = new Door(_master) { Model = new Model { File = "Door.nif" } };
        _master.Doors.Add(door);
        var cell = Interior(_master);
        var room = Place(_master, cell, Static(_master, "Room.nif"), new P3Float(0, 0, 0));
        var plain = Place(_master, cell, door, new P3Float(1, 0, 0));
        plain.MultiBoundReference.SetTo(room.FormKey);
        var load = Place(_master, cell, door, new P3Float(2, 0, 0));
        load.TeleportDestination = new TeleportDestination { Door = plain.ToLink() };

        var refs = Reader().Read(cell.FormKey, precombine: true, previs: true, Masters).Refs;

        refs.Select(r => (r.Kind, r.Facts, r.Room)).ShouldBe(
        [
            (PrevisBaseKind.Static, PrevisFacts.None, 0u),
            (PrevisBaseKind.Door, PrevisFacts.None, room.FormKey.ID),
            (PrevisBaseKind.Door, PrevisFacts.LoadDoor, 0u),
        ]);
    }

    [Fact]
    public void AnExteriorTakesItsTerrainElseItsParentsAndTheWorldspacesPersistentReferencesInItsGrid()
    {
        var parent = Worldspace(_master);
        var parentCell = Exterior(_master, parent, 1, 2);
        parentCell.Landscape = Land(_master, 7, 5);
        var world = Worldspace(_master);
        world.Parent = new WorldspaceParent { Worldspace = parent.ToLink(), Flags = WorldspaceParent.Flag.UseLandData };
        world.LandDefaults = new WorldspaceLandDefaults { DefaultLandHeight = -100 };
        var own = Exterior(_master, world, 0, 0);
        own.Landscape = Land(_master, 3, -2);
        var borrowing = Exterior(_master, world, 1, 2);
        var wall = Static(_master, "Wall.nif");
        world.TopCell = new Cell(_master);
        var inside = Place(_master, world.TopCell, wall, new P3Float((1 * 4096) + 10, (2 * 4096) + 10, 0), persistent: true);
        Place(_master, world.TopCell, wall, new P3Float(10, 10, 0), persistent: true);
        var reader = Reader();

        var a = reader.Read(own.FormKey, precombine: true, previs: true, Masters).Exterior!;
        var b = reader.Read(borrowing.FormKey, precombine: true, previs: true, Masters);

        (a.WorldspaceId, a.WorldspacePlugin, a.X, a.Y, a.DefaultLand).ShouldBe((world.FormKey.ID, "Master.esm", 0, 0, -100f));
        (a.Land!.FormId, a.Land.Offset, a.Land.Deltas[(1 * 33) + 2]).ShouldBe((own.Landscape.FormKey.ID, 3f, (sbyte)-2));
        (b.Exterior!.Land!.Offset, b.Exterior.Land.Deltas[(1 * 33) + 2]).ShouldBe((7f, (sbyte)5));
        b.Refs.Select(r => r.FormId).ShouldBe([inside.FormKey.ID]);
    }

    [Fact]
    public void ARecipesReferenceNearAWorkbenchIsMarkedAndOneFarAwayIsNot()
    {
        var workshop = new Keyword(_master) { EditorID = "WorkshopKeyword" };
        _master.Keywords.Add(workshop);
        _master.DefaultObjects.Add(new DefaultObject(_master) { EditorID = "Workshop", Object = workshop.ToNullableLink<IFallout4MajorRecordGetter>() });
        var bench = new Furniture(_master) { Model = new Model { File = "Bench.nif" }, Keywords = [workshop.ToLink()] };
        _master.Furniture.Add(bench);
        var crate = Static(_master, "Crate.nif");
        _master.ConstructibleObjects.Add(new ConstructibleObject(_master) { CreatedObject = crate.ToNullableLink<IConstructibleObjectTargetGetter>() });
        var cell = Interior(_master);
        Place(_master, cell, bench, new P3Float(0, 0, 0));
        Place(_master, cell, crate, new P3Float(4000, 0, 0));
        Place(_master, cell, crate, new P3Float(6000, 0, 0));

        var refs = Reader().Read(cell.FormKey, precombine: true, previs: true, Masters).Refs;

        refs.Select(r => r.Facts.HasFlag(PrevisFacts.Workshop)).ShouldBe([false, true, false]);
    }

    [Fact]
    public void ABuildAreaThatStartsDisabledMarksWhatIsInIt()
    {
        Keyword Default(string use)
        {
            var keyword = new Keyword(_master);
            _master.Keywords.Add(keyword);
            _master.DefaultObjects.Add(new DefaultObject(_master) { EditorID = use, Object = keyword.ToNullableLink<IFallout4MajorRecordGetter>() });
            return keyword;
        }
        var (workshop, linked) = (Default("Workshop"), Default("WorkshopLinkedPrimitiveKeyword"));
        var bench = new Furniture(_master) { Model = new Model { File = "Bench.nif" }, Keywords = [workshop.ToLink()] };
        _master.Furniture.Add(bench);
        var (crate, box) = (Static(_master, "Crate.nif"), new Static(_master));
        _master.Statics.Add(box);
        _master.ConstructibleObjects.Add(new ConstructibleObject(_master) { CreatedObject = crate.ToNullableLink<IConstructibleObjectTargetGetter>() });
        var cell = Interior(_master);
        var table = Place(_master, cell, bench, new P3Float(0, 0, 0));
        var area = Place(_master, cell, box, new P3Float(1000, 0, 0));
        area.MajorRecordFlagsRaw = 0x800;
        area.Primitive = new PlacedPrimitive { Bounds = new P3Float(200, 200, 200), Type = PlacedPrimitive.TypeEnum.Box };
        area.LinkedReferences.Add(new LinkedReferences { KeywordOrReference = linked.ToLink<IKeywordLinkedReferenceGetter>(), Reference = table.ToLink<IPlacedGetter>() });
        Place(_master, cell, crate, new P3Float(1050, 0, 0));
        Place(_master, cell, crate, new P3Float(500, 0, 0));

        var refs = Reader().Read(cell.FormKey, precombine: true, previs: true, Masters).Refs;

        refs.Select(r => r.Facts.HasFlag(PrevisFacts.Workshop)).ShouldBe([false, true, false]);
    }

    private IReadOnlyList<IFallout4ModGetter> Mods => [_master, _mod];

    private PrevisNumbers Masters => new([_master.ModKey, _mod.ModKey, Patch]);

    private PrevisCellReader Reader() => new(Mods, Mods.ToImmutableLinkCache());

    private static Static Static(Fallout4Mod mod, string model)
    {
        var s = new Static(mod) { Model = new Model { File = model }, ObjectBounds = new ObjectBounds { First = new P3Int16(-1, -1, -1), Second = new P3Int16(1, 1, 1) } };
        mod.Statics.Add(s);
        return s;
    }

    private static MaterialSwap Swap(Fallout4Mod mod, params (string From, string To, float? Remap)[] subs)
    {
        var s = new MaterialSwap(mod);
        s.Substitutions.AddRange(subs.Select(x => new MaterialSubstitution { OriginalMaterial = x.From, ReplacementMaterial = x.To, ColorRemappingIndex = x.Remap }));
        mod.MaterialSwaps.Add(s);
        return s;
    }

    private static Cell Interior(Fallout4Mod mod)
    {
        var cell = new Cell(mod) { Flags = Cell.Flag.IsInteriorCell };
        mod.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [cell] }] });
        return cell;
    }

    private static Cell Override(Fallout4Mod mod, Cell cell)
    {
        var over = new Cell(cell.FormKey, Fallout4Release.Fallout4) { Flags = cell.Flags };
        mod.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [over] }] });
        return over;
    }

    private static Worldspace Worldspace(Fallout4Mod mod)
    {
        var world = new Worldspace(mod);
        mod.Worldspaces.Add(world);
        return world;
    }

    private static Cell Exterior(Fallout4Mod mod, Worldspace world, int x, int y)
    {
        var cell = new Cell(mod) { Grid = new CellGrid { Point = new P2Int(x, y) } };
        world.SubCells.Add(new WorldspaceBlock { BlockNumberX = 0, BlockNumberY = 0, Items = [new WorldspaceSubBlock { BlockNumberX = 0, BlockNumberY = 0, Items = [cell] }] });
        return cell;
    }

    private static Landscape Land(Fallout4Mod mod, float offset, sbyte at2x1)
    {
        var map = new Array2d<sbyte>(new P2Int(33, 33), 0);
        map[2, 1] = at2x1;
        return new Landscape(mod) { VertexHeightMap = new LandscapeVertexHeightMap { Offset = offset, HeightMap = map } };
    }

    private static PlacedObject Place(Fallout4Mod mod, Cell cell, IFallout4MajorRecordGetter baseRecord, P3Float at, bool persistent = false)
    {
        var placed = new PlacedObject(mod) { Base = new FormLinkNullable<IPlaceableObjectGetter>(baseRecord.FormKey), Position = at };
        (persistent ? cell.Persistent : cell.Temporary).Add(placed);
        return placed;
    }
}
