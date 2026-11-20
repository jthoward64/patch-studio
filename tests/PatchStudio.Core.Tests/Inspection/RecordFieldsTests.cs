// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Inspection;
using Shouldly;

namespace PatchStudio.Core.Tests.Inspection;

public sealed class RecordFieldsTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReadsEveryFieldAsATree(bool fromDisk)
    {
        using var tree = new TempTree();
        var mod = new SkyrimMod(ModKey.FromFileName("Test.esp"), SkyrimRelease.SkyrimSE);
        var heavy = mod.Keywords.AddNew("ArmorHeavy");
        var cuirass = mod.Keywords.AddNew("ArmorCuirass");
        var armor = mod.Armors.AddNew("IronCuirass");
        armor.Name = "Iron Cuirass";
        armor.Value = 125;
        armor.Weight = 30;
        armor.Keywords = [heavy.ToLink(), cuirass.ToLink()];
        armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
        armor.WorldModel = new GenderedItem<ArmorModel?>(new ArmorModel { Model = new Model { File = @"Armor\Iron\Cuirass.nif" } }, null);
        var path = tree.Path("Test.esp");
        mod.WriteToBinary(path);
        using var overlay = SkyrimMod.CreateFromBinaryOverlay(path, SkyrimRelease.SkyrimSE);
        var record = fromDisk ? overlay.Armors.Single() : armor;

        var fields = RecordFields.Read(record).ToDictionary(f => f.Name);

        fields.Keys.First().ShouldBe("MajorRecordFlagsRaw");
        fields["EditorID"].Value.ShouldBe("IronCuirass");
        fields["Name"].Value.ShouldBe("Iron Cuirass");
        fields["Value"].Value.ShouldBe("125");
        fields["Weight"].Value.ShouldBe("30");
        fields["Keywords"].Children.Select(k => (k.Name, k.Value)).ShouldBe([($"[{heavy.FormKey}]", heavy.FormKey.ToString()), ($"[{cuirass.FormKey}]", cuirass.FormKey.ToString())]);
        fields["BodyTemplate"].Children.Single(c => c.Name == "FirstPersonFlags").Value.ShouldBe("Body");
        var male = fields["WorldModel"].Children.Single(c => c.Name == "Male");
        male.Children.Single(c => c.Name == "Model").Children.Single(c => c.Name == "File").Value.ShouldBe(@"Armor\Iron\Cuirass.nif");
        fields["ObjectEffect"].Value.ShouldBeNull();
    }

    [Fact]
    public void RecordsInsideARecordAreCountedNotExpanded()
    {
        var mod = new SkyrimMod(ModKey.FromFileName("Test.esp"), SkyrimRelease.SkyrimSE);
        var cell = new Cell(mod);
        cell.Persistent.Add(new PlacedObject(mod));
        cell.Persistent.Add(new PlacedObject(mod));

        var persistent = RecordFields.Read(cell).Single(f => f.Name == "Persistent");

        persistent.Value.ShouldBe("2");
        persistent.Children.ShouldBeEmpty();
    }
}
