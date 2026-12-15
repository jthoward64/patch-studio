// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Import;

public sealed class CarriedFieldsTests
{
    [Fact]
    public void AnImportedFieldNoEditCoversIsCarriedFromTheStoredRecordIntoTheExportKeptThroughTheFolderAndLeftOutByAMask()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        (cuirass.Name, cuirass.Weight, cuirass.EnchantmentAmount) = ("Iron Cuirass", 30, 1);
        tree.Dir($"{mods}/Base");
        tree.Dir($"{mods}/Mine");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        var mine = new SkyrimMod(ModKey.FromFileName("Mine.esp"), SkyrimRelease.SkyrimSE);
        var over = mine.Armors.GetOrAddAsOverride(cuirass);
        (over.EnchantmentAmount, over.RagdollConstraintTemplate) = (7, "Mine");
        mine.WriteToBinary(tree.Path($"{mods}/Mine/Mine.esp"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Mine.esp\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Mine\n+Base\n"));
        var session = new ProjectSession(data, Project.New("P", null), []);
        var imported = EspImporter.Import(session.Records, mine.ModKey);
        var run = LayerRun.Imported("import:plugin", new Dictionary<string, object>());

        session.Generate("i", new GeneratedStep("Mine.esp", EspWriter.Id, run, imported.Actions) { Carried = imported.Stored });

        var layer = session.Project.Layers.Single(l => l.Id == "i");
        layer.Carried.ShouldHaveSingleItem().FormKey.ShouldBe(cuirass.FormKey);
        session.Replay.AllOn[cuirass.FormKey].Select(e => e.Edit.Change).ShouldBe([new CarryField("i", "EnchantmentAmount"), new CarryField("i", "RagdollConstraintTemplate")], ignoreOrder: true);
        IArmorGetter Exported(ProjectSession from, string name)
        {
            from.ExportAs(ExportFormat.Plugin, tree.Path("out"), name);
            using var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path($"out/{name}.esp"), SkyrimRelease.SkyrimSE);
            return written.Armors.Single().DeepCopy();
        }
        ProjectFolder.Save(tree.Path("project"), session.Project);
        Directory.GetDirectories(tree.Path("project/runs")).ShouldHaveSingleItem();
        var loaded = ProjectFolder.Load(tree.Path("project")).Unwrap().Project;
        loaded.Layers.Single(l => l.Id == "i").Carried.ShouldHaveSingleItem().ShouldBeAssignableTo<IArmorGetter>().ShouldNotBeNull().EnchantmentAmount.ShouldBe((ushort)7);

        // with the imported plugin off, only the stored record gives those fields
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var without = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), loaded, []);
        var exported = Exported(without, "Out");
        (exported.EnchantmentAmount, exported.RagdollConstraintTemplate, exported.Weight, exported.Name?.String).ShouldBe(((ushort)7, "Mine", 30f, "Iron Cuirass"));
        without.Do([new MaskEdits("i", [new MaskEntry(cuirass.FormKey, new CarryField("i", "EnchantmentAmount"))])]);
        var masked = Exported(without, "Masked");
        (masked.EnchantmentAmount, masked.RagdollConstraintTemplate).ShouldBe(((ushort)1, "Mine"));
        FieldCopy.Differing(cuirass, over).ShouldBe(["EnchantmentAmount", "RagdollConstraintTemplate"], ignoreOrder: true);
    }
}
