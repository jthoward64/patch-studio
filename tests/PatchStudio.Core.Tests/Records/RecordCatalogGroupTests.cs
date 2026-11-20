// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;
using Mutagen.Bethesda.Plugins.Meta;
using Mutagen.Bethesda.Plugins.Records;
using Noggog;
using PatchStudio.Core.Import;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Records;
using Shouldly;
using Fo4 = Mutagen.Bethesda.Fallout4;
using Sk = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Tests.Records;

public sealed class RecordCatalogGroupTests
{
    [Fact]
    public void EverySkyrimTypesCatalogIsTheOneReadFromEveryPlugin()
    {
        using var tree = new TempTree();
        var master = new Sk.SkyrimMod(ModKey.FromFileName("Base.esm"), Sk.SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("Cuirass");
        cuirass.Name = "Cuirass";
        master.Keywords.AddNew("Heavy");
        var level = new Sk.GlobalShort(master) { EditorID = "Level", Data = 3 };
        master.Globals.Add(level);
        master.Globals.Add(new Sk.GlobalFloat(master) { EditorID = "Rate", Data = 0.5f });
        master.GameSettings.Add(new Sk.GameSettingInt(master) { EditorID = "iMax", Data = 9 });
        var inside = new Sk.SkyrimMod(ModKey.FromFileName("Inside.esp"), Sk.SkyrimRelease.SkyrimSE);
        var interior = new Sk.Cell(inside) { EditorID = "Interior", Flags = Sk.Cell.Flag.IsInteriorCell };
        interior.NavigationMeshes.Add(new Sk.NavigationMesh(inside) { EditorID = "InteriorNavmesh" });
        inside.Cells.Records.Add(new Sk.CellBlock
        {
            BlockNumber = 0,
            GroupType = Sk.GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new Sk.CellSubBlock { BlockNumber = 0, GroupType = Sk.GroupTypeEnum.InteriorCellSubBlock, Cells = [interior] }],
        });
        var outside = new Sk.SkyrimMod(ModKey.FromFileName("Outside.esp"), Sk.SkyrimRelease.SkyrimSE);
        var exterior = new Sk.Cell(outside) { EditorID = "Exterior", Grid = new Sk.CellGrid { Point = new P2Int(1, 1) }, Landscape = new Sk.Landscape(outside) };
        exterior.NavigationMeshes.Add(new Sk.NavigationMesh(outside) { EditorID = "ExteriorNavmesh" });
        outside.Worldspaces.AddNew("World").SubCells.Add(new Sk.WorldspaceBlock
        {
            GroupType = Sk.GroupTypeEnum.ExteriorCellBlock,
            Items = [new Sk.WorldspaceSubBlock { GroupType = Sk.GroupTypeEnum.ExteriorCellSubBlock, Items = [exterior] }],
        });
        var talk = new Sk.SkyrimMod(ModKey.FromFileName("Talk.esp"), Sk.SkyrimRelease.SkyrimSE);
        talk.DialogTopics.AddNew("Topic").Responses.Add(new Sk.DialogResponses(talk) { EditorID = "Response" });
        var patch = new Sk.SkyrimMod(ModKey.FromFileName("Patch.esp"), Sk.SkyrimRelease.SkyrimSE);
        patch.Armors.GetOrAddAsOverride(cuirass).Name = "Rusty Cuirass";
        patch.Globals.GetOrAddAsOverride((Sk.IGlobalGetter)level);
        var linker = inside.ToImmutableLinkCache<Sk.ISkyrimMod, Sk.ISkyrimModGetter>();
        linker.ResolveContext<Sk.ICell, Sk.ICellGetter>(interior.FormKey).GetOrAddAsOverride(patch).EditorID = "InteriorPatched";
        var keywords = new Sk.SkyrimMod(ModKey.FromFileName("Keywords.esp"), Sk.SkyrimRelease.SkyrimSE);
        keywords.Keywords.AddNew("Light");

        var data = Game(tree, GameRelease.SkyrimSE, master, inside, outside, talk, patch, keywords);

        CatalogsMatchEveryPlugin(data, "Cell", "Landscape", "NavigationMesh", "DialogResponses");
        data.PluginGroups.Of(keywords.ModKey)!.Select(l => l.Type).ShouldBe(["KYWD"]);
    }

    [Fact]
    public void EveryFallout4TypesCatalogIsTheOneReadFromEveryPlugin()
    {
        using var tree = new TempTree();
        var master = new Fo4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fo4.Fallout4Release.Fallout4);
        master.Weapons.AddNew("Gun");
        var suppressor = new Fo4.WeaponModification(master) { EditorID = "mod_Suppressor" };
        master.ObjectModifications.Add(suppressor);
        master.ObjectModifications.Add(new Fo4.ArmorModification(master) { EditorID = "mod_Lining" });
        var patch = new Fo4.Fallout4Mod(ModKey.FromFileName("Patch.esp"), Fo4.Fallout4Release.Fallout4);
        patch.ObjectModifications.GetOrAddAsOverride((Fo4.IAObjectModificationGetter)suppressor);
        patch.Keywords.AddNew("Tag");
        var quests = new Fo4.Fallout4Mod(ModKey.FromFileName("Quests.esp"), Fo4.Fallout4Release.Fallout4);
        var quest = quests.Quests.AddNew("Quest");
        var topic = new Fo4.DialogTopic(quests) { EditorID = "Topic" };
        topic.Responses.Add(new Fo4.DialogResponses(quests) { EditorID = "Response" });
        quest.DialogTopics.Add(topic);
        quest.DialogBranches.Add(new Fo4.DialogBranch(quests) { EditorID = "Branch" });
        quest.Scenes.Add(new Fo4.Scene(quests) { EditorID = "Scene" });
        var outside = new Fo4.Fallout4Mod(ModKey.FromFileName("Outside.esp"), Fo4.Fallout4Release.Fallout4);
        var exterior = new Fo4.Cell(outside) { EditorID = "Exterior", Grid = new Fo4.CellGrid { Point = new P2Int(1, 1) }, Landscape = new Fo4.Landscape(outside) };
        exterior.NavigationMeshes.Add(new Fo4.NavigationMesh(outside) { EditorID = "ExteriorNavmesh" });
        outside.Worldspaces.AddNew("World").SubCells.Add(new Fo4.WorldspaceBlock
        {
            GroupType = Fo4.GroupTypeEnum.ExteriorCellBlock,
            Items = [new Fo4.WorldspaceSubBlock { GroupType = Fo4.GroupTypeEnum.ExteriorCellSubBlock, Items = [exterior] }],
        });

        CatalogsMatchEveryPlugin(
            Game(tree, GameRelease.Fallout4, master, quests, outside, patch),
            "Cell", "Landscape", "NavigationMesh", "DialogTopic", "DialogBranch", "DialogResponses", "Scene");
    }

    [Fact]
    public void APluginWhoseGroupsCannotBeToldIsStillOpenedAndReportedUnreadable()
    {
        using var tree = new TempTree();
        var master = new Sk.SkyrimMod(ModKey.FromFileName("Base.esm"), Sk.SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Cuirass");
        var cut = new Sk.SkyrimMod(ModKey.FromFileName("Cut.esp"), Sk.SkyrimRelease.SkyrimSE);
        cut.Armors.AddNew("Helmet");
        var data = Game(tree, GameRelease.SkyrimSE, master, cut);
        var path = tree.Path("game/Data/Cut.esp");
        File.WriteAllBytes(path, File.ReadAllBytes(path)[..^4]);
        var armor = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Armor");

        data.PluginGroups.Of(cut.ModKey).ShouldBeNull();
        var catalog = RecordCatalog.Read(data, armor);

        catalog.Records.Select(r => r.EditorId).ShouldContain("Cuirass");
        catalog.Unreadable.ShouldHaveSingleItem().Plugin.ShouldBe(cut.ModKey);
    }

    [Fact]
    public void AGroupRunningPastTheEndOfThePluginLeavesItsGroupsUntold()
    {
        var master = new Sk.SkyrimMod(ModKey.FromFileName("Base.esm"), Sk.SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Cuirass");
        master.Keywords.AddNew("Heavy");
        using var whole = new MemoryStream();
        ((IModGetter)master).WriteToBinary(whole);
        var constants = GameConstants.Get(GameRelease.SkyrimSE);

        whole.Position = 0;
        PluginGroupLabels.Read(whole, constants)!.Select(l => l.Type).Order().ShouldBe(["ARMO", "KYWD"]);
        PluginGroupLabels.Read(new MemoryStream(whole.ToArray()[..^1]), constants).ShouldBeNull();
    }

    [Fact]
    public void TypesSharingAGroupHaveItsLabelAndNestedTypesTheirContainersLabels()
    {
        string? Labels(GameRelease release, string name) =>
            TopGroups.Of(release, RecordKinds.For(release).Single(k => k.Name == name)) is { } labels ? string.Join(",", labels.Select(l => l.Type).Order()) : null;

        Labels(GameRelease.SkyrimSE, "Armor").ShouldBe("ARMO");
        Labels(GameRelease.SkyrimSE, "GlobalShort").ShouldBe("GLOB");
        Labels(GameRelease.SkyrimSE, "GameSettingInt").ShouldBe("GMST");
        Labels(GameRelease.SkyrimSE, "Cell").ShouldBe("CELL,WRLD");
        Labels(GameRelease.SkyrimSE, "DialogResponses").ShouldBe("DIAL");
        Labels(GameRelease.Fallout4, "WeaponModification").ShouldBe("OMOD");
        Labels(GameRelease.Fallout4, "Scene").ShouldBe("QUST");
    }

    private static GameData Game(TempTree tree, GameRelease release, params IModGetter[] mods) => Game(tree, release, mods, []);

    private static GameData Game(TempTree tree, GameRelease release, IModGetter[] mods, params string[] others)
    {
        tree.Dir("game/Data");
        foreach (var mod in mods)
        {
            mod.WriteToBinary(tree.Path($"game/Data/{mod.ModKey.FileName}"));
        }
        tree.File("plugins.txt", string.Concat(mods.Select(m => m.ModKey.FileName.String).Concat(others).Select(p => $"*{p}\n")));
        return GameData.Load(DataSource.FromGameData(release, tree.Path("game"), tree.Path("plugins.txt")));
    }

    private static void CatalogsMatchEveryPlugin(GameData data, params string[] filled)
    {
        var kinds = RecordKinds.For(data.Source.Release);
        kinds.Where(k => TopGroups.Of(data.Source.Release, k) is null).ShouldBeEmpty();
        var kindsWithRecords = 0;
        foreach (var kind in kinds)
        {
            var catalog = RecordCatalog.Read(data, kind);
            var expected = EveryPlugin(data, kind);
            catalog.Unreadable.ShouldBeEmpty();
            Lines(catalog.Records).ShouldBe(Lines(expected), kind.Name);
            kindsWithRecords += expected.Count > 0 ? 1 : 0;
            if (filled.Contains(kind.Name))
            {
                expected.ShouldNotBeEmpty(kind.Name);
            }
        }
        kindsWithRecords.ShouldBeGreaterThan(2);
    }

    // the catalog read with every active plugin opened
    private static List<RecordSummary> EveryPlugin(GameData data, RecordKind kind)
    {
        var reader = new PluginReader(data);
        var types = RecordReaders.For(data.Source.Release);
        var winners = new Dictionary<FormKey, RecordSummary>();
        foreach (var plugin in data.LoadOrder.Active.Select(p => p.ModKey))
        {
            using var mod = reader.Open(plugin);
            foreach (var r in kind.In(mod))
            {
                var record = new RecordSummary(r.FormKey, r.EditorID, (r as INamedGetter)?.Name, [plugin], types.Type(r));
                winners[r.FormKey] = winners.TryGetValue(r.FormKey, out var earlier) ? record with { Overrides = [.. earlier.Overrides, plugin] } : record;
            }
        }
        return [.. winners.Values];
    }

    private static List<string> Lines(IEnumerable<RecordSummary> records) =>
        [.. records.Select(r => $"{r.FormKey} {r.EditorId} {r.Name} {r.Type} {string.Join(",", r.Overrides.Select(o => o.FileName.String))}").Order(StringComparer.Ordinal)];
}
