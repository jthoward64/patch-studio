// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Inspection;

public sealed class RecordInspectorTests
{
    [Fact]
    public void ReadsTheRecordFromEachPluginInItsChain()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        cuirass.Name = "Iron Cuirass";
        cuirass.Value = 125;
        var heavy = master.Keywords.AddNew("ArmorHeavy");
        cuirass.Keywords = [heavy.ToLink()];
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        patch.Armors.GetOrAddAsOverride(cuirass).Name = "Rusty Cuirass";
        tree.Dir($"{mods}/Patch");
        patch.WriteToBinary(tree.Path($"{mods}/Patch/Patch.esp"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Patch.esp\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Patch\n+Base\n"));
        var armor = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Armor");
        var summary = RecordCatalog.Read(data, armor).Records.Single();

        var inspected = RecordInspector.Read(data, armor, summary);

        inspected.Layers.ShouldBe(["Base.esm", "Patch.esp"]);
        var fields = inspected.Fields.ToDictionary(f => f.Name);
        fields["Name"].Values.ShouldBe(["Iron Cuirass", "Rusty Cuirass"]);
        fields["Name"].SetBy.ShouldBe(1);
        fields["Value"].SetBy.ShouldBe(0);
        RecordInspector.Read(data, armor, summary, name: k => k == heavy.FormKey ? "ArmorHeavy" : null)
            .Fields.Single(f => f.Name == "Keywords").Children.ShouldHaveSingleItem().Values.ShouldAllBe(v => v == $"ArmorHeavy ({heavy.FormKey})");
    }

    [Fact]
    public void ShowsOnlyTheEditedFieldOfACellWhoseEditsLayerComesFromTheStore()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var inside = new Cell(master) { EditorID = "Inside", Flags = Cell.Flag.IsInteriorCell };
        inside.Temporary.Add(new PlacedObject(master));
        inside.Persistent.Add(new PlacedObject(master));
        inside.NavigationMeshes.Add(new NavigationMesh(master));
        master.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [inside] }] });
        var location = master.Locations.AddNew("Home");
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var kind = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Cell");
        var summary = RecordCatalog.Read(data, kind).Records.Single();
        var edited = ((ICellGetter)new RecordStore(data).Get(kind, [summary])[summary.FormKey]).DeepCopy();
        edited.Location.SetTo(location);

        var inspected = RecordInspector.Read(data, kind, summary, [("Edits", edited)]);

        inspected.Fields.Where(f => f.Changed).Select(f => f.Name).ShouldBe(["Location"]);
    }
}
