// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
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
    private static readonly ModKey Mine = ModKey.FromFileName("Mine.esp");
    private static readonly FormKey Made = new(ProjectRecords.Plugin, 0x800);

    [Fact]
    public void AnImportedFieldNoEditCoversIsCarriedFromTheStoredRecordIntoTheExportKeptThroughTheFolderAndLeftOutByAMask()
    {
        using var tree = new TempTree();
        var (data, cuirass, over) = Modlist(tree);
        var session = new ProjectSession(data, Project.New("P", null), tree.Path("project"), []);
        var imported = EspImporter.Import(session.Records, Mine, session.Project);
        var run = LayerRun.Imported("import:plugin", new Dictionary<string, object>());

        session.Generate("i", new GeneratedStep("Mine.esp", EspWriter.Id, run, imported.Actions) { Carried = imported.Stored });

        var layer = session.Project.Layers.Single(l => l.Id == "i");
        layer.Carried.ShouldHaveSingleItem().FormKey.ShouldBe(cuirass.FormKey);
        session.Replay.AllOn[cuirass.FormKey].Select(e => e.Edit.Change).Cast<CarryField>().Select(c => c.Field).ShouldBe(["EnchantmentAmount", "RagdollConstraintTemplate"], ignoreOrder: true);
        IArmorGetter Exported(ProjectSession from, string name)
        {
            from.ExportAs(ExportFormat.Plugin, tree.Path("out"), name);
            using var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path($"out/{name}.esp"), SkyrimRelease.SkyrimSE);
            return written.Armors.Single().DeepCopy();
        }
        ProjectFolder.Create(tree.Path("project"), session.Project);
        Directory.GetDirectories(tree.Path("project/runs")).ShouldHaveSingleItem();
        var loaded = ProjectFolder.Load(tree.Path("project")).Unwrap().Project;
        loaded.Layers.Single(l => l.Id == "i").Carried.ShouldHaveSingleItem().ShouldBeAssignableTo<IArmorGetter>().ShouldNotBeNull().EnchantmentAmount.ShouldBe((ushort)7);

        // with the imported plugin off, only the stored record gives those fields
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var without = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), loaded, tree.Path("project"), []);
        var exported = Exported(without, "Out");
        (exported.EnchantmentAmount, exported.RagdollConstraintTemplate, exported.Weight, exported.Name?.String).ShouldBe(((ushort)7, "Mine", 30f, "Iron Cuirass"));
        without.Do([new MaskEdits("i", [new MaskEntry(cuirass.FormKey, new CarryField("EnchantmentAmount"))])]);
        var masked = Exported(without, "Masked");
        (masked.EnchantmentAmount, masked.RagdollConstraintTemplate).ShouldBe(((ushort)1, "Mine"));
        FieldCopy.Differing(cuirass, over).ShouldBe(["EnchantmentAmount", "RagdollConstraintTemplate"], ignoreOrder: true);
    }

    [Fact]
    public void TheSameImportInTwoLayersIsStoredOnceAndStillCarriesItsFields()
    {
        using var tree = new TempTree();
        var (data, cuirass, _) = Modlist(tree);
        var session = new ProjectSession(data, Project.New("P", null), tree.Path("project"), []);
        var imported = EspImporter.Import(session.Records, Mine, session.Project);
        var run = LayerRun.Imported("import:plugin", new Dictionary<string, object>());

        session.Generate("i", new GeneratedStep("Mine.esp", EspWriter.Id, run, imported.Actions) { Carried = imported.Stored });
        session.Generate("j", new GeneratedStep("Mine.esp", EspWriter.Id, run, imported.Actions) { Carried = imported.Stored });
        ProjectFolder.Create(tree.Path("project"), session.Project);

        Directory.GetFiles(tree.Path("project/runs")).ShouldHaveSingleItem();
        Directory.GetDirectories(tree.Path("project/runs")).ShouldHaveSingleItem();
        var loaded = ProjectFolder.Load(tree.Path("project")).Unwrap().Project;
        loaded.Layers.Where(l => l.Run is not null).Select(l => l.Carried.Single().FormKey).ShouldBe([cuirass.FormKey, cuirass.FormKey]);
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var without = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), loaded, tree.Path("project"), []);
        without.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");
        using var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        (written.Armors.Single().EnchantmentAmount, written.Armors.Single().RagdollConstraintTemplate).ShouldBe(((ushort)7, "Mine"));
    }

    [Fact]
    public void LayersImportedFromAZipBringTheRecordsTheyCreateAndStoreUnderFreeIdsAndTheExportCarriesTheirFields()
    {
        using var tree = new TempTree();
        var (data, cuirass, _) = Modlist(tree);
        var stored = new Armor(Made, SkyrimRelease.SkyrimSE) { EditorID = "PS_Made", Weight = 12, TemplateArmor = cuirass.ToNullableLink() };
        var run = new LayerRun("synthesis:x", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch);
        var generated = new RulesLayer(
            "g", "Made", EspWriter.Id,
            [new Rule(new FormIs(Made), [new SetName("Made"), new CarryField("Weight"), new CarryField("TemplateArmor")]), new Rule(new FormIs(cuirass.FormKey), [new ReplaceLinks(cuirass.FormKey, Made)])],
            [new CreateRecord("Armor", Made, "PS_Made")])
        {
            Run = run,
            Carried = [stored],
            Mask = [new MaskEntry(Made, new AddKeyword(new KeywordForm(Made)))],
        };
        var source = new Project("Source", null, [generated], [new LayerItem("g")]);
        ProjectArchive.Export(source, tree.Path("Source.zip"));
        var target = Project.Of([new CreateRecord("Armor", Made, "PS_Here")], "Target");

        var merged = ProjectMerge.Merge(target, ProjectArchive.Read(tree.Path("Source.zip"), tree.Path("layers")).Unwrap().Project, new HashSet<string> { "g" }, GameRelease.SkyrimSE);
        ProjectFolder.Create(tree.Path("project"), merged);
        var loaded = ProjectFolder.Load(tree.Path("project")).Unwrap().Project;

        var moved = new FormKey(ProjectRecords.Plugin, ProjectRecords.First(GameRelease.SkyrimSE, null));
        var layer = loaded.Layers.Single(l => l.Name == "Made");
        layer.Created.ShouldBe([new CreateRecord("Armor", moved, "PS_Made")]);
        layer.Rules.Select(r => r.Filter).ShouldBe([new FormIs(moved), new FormIs(cuirass.FormKey)]);
        layer.Rules[1].Changes.ShouldBe([new ReplaceLinks(cuirass.FormKey, moved)]);
        layer.Mask.ShouldBe([new MaskEntry(moved, new AddKeyword(new KeywordForm(moved)))]);
        layer.Carried.ShouldHaveSingleItem().FormKey.ShouldBe(moved);
        var session = new ProjectSession(data, loaded, tree.Path("project"), []);
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");
        using var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        var made = written.Armors.Single(a => a.EditorID == "PS_Made");
        (made.Name?.String, made.Weight, made.TemplateArmor.FormKey).ShouldBe(("Made", 12f, cuirass.FormKey));
        written.Armors.Single(a => a.EditorID == "PS_Here").Weight.ShouldBe(0f);
    }

    [Fact]
    public void AnImportedPluginsNewRecordsComeInAsTheProjectsWithEveryReferenceToThemFollowingIntoTheExport()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        (cuirass.Name, cuirass.Weight) = ("Iron Cuirass", 30);
        tree.Dir($"{mods}/Base");
        tree.Dir($"{mods}/Mine");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        var mine = new SkyrimMod(Mine, SkyrimRelease.SkyrimSE);
        var tag = mine.Keywords.AddNew("MineTag");
        var hood = mine.Armors.AddNew("MineHood");
        (hood.Name, hood.Weight, hood.Keywords, hood.TemplateArmor) = ("Mine Hood", 2, [tag.ToLink()], cuirass.ToNullableLink());
        mine.Armors.GetOrAddAsOverride(cuirass).Keywords = [tag.ToLink()];
        mine.WriteToBinary(tree.Path($"{mods}/Mine/Mine.esp"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Mine.esp\n");
        var session = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Mine\n+Base\n")), Project.New("P", null), tree.Path("project"), []);

        var imported = EspImporter.Import(session.Records, Mine, session.Project);
        session.Generate("i", new GeneratedStep("Mine.esp", EspWriter.Id, LayerRun.Imported("import:plugin", new Dictionary<string, object>()), imported.Actions) { Carried = imported.Stored });

        imported.Carried.ShouldBeEmpty();
        var created = session.Project.Layers.Single(l => l.Id == "i").Created;
        created.Select(c => (c.RecordType, c.EditorId, c.Record.ModKey)).ShouldBe([("Keyword", "MineTag", ProjectRecords.Plugin), ("Armor", "MineHood", ProjectRecords.Plugin)], ignoreOrder: true);
        var madeTag = created.Single(c => c.EditorId == "MineTag").Record;
        session.Replay.AllOn[cuirass.FormKey].Select(e => e.Edit.Change).ShouldBe([new AddKeyword(new KeywordForm(madeTag))]);
        ProjectFolder.Create(tree.Path("project"), session.Project);
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var without = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), ProjectFolder.Load(tree.Path("project")).Unwrap().Project, tree.Path("project"), []);
        without.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");
        using var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        var writtenTag = written.Keywords.Single(k => k.EditorID == "MineTag").FormKey;
        writtenTag.ModKey.ShouldBe(ModKey.FromFileName("Out.esp"));
        var writtenHood = written.Armors.Single(a => a.EditorID == "MineHood");
        (writtenHood.Name?.String, writtenHood.Weight, writtenHood.TemplateArmor.FormKey).ShouldBe(("Mine Hood", 2f, cuirass.FormKey));
        writtenHood.Keywords!.Select(k => k.FormKey).ShouldBe([writtenTag]);
        written.Armors.Single(a => a.FormKey == cuirass.FormKey).Keywords!.Select(k => k.FormKey).ShouldBe([writtenTag]);
    }

    // Base.esm with an iron cuirass, and Mine.esp overriding it with fields no Edit says
    private static (GameData Data, Armor Cuirass, Armor Over) Modlist(TempTree tree)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        (cuirass.Name, cuirass.Weight, cuirass.EnchantmentAmount) = ("Iron Cuirass", 30, 1);
        tree.Dir($"{mods}/Base");
        tree.Dir($"{mods}/Mine");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        var mine = new SkyrimMod(Mine, SkyrimRelease.SkyrimSE);
        var over = mine.Armors.GetOrAddAsOverride(cuirass);
        (over.EnchantmentAmount, over.RagdollConstraintTemplate) = (7, "Mine");
        mine.WriteToBinary(tree.Path($"{mods}/Mine/Mine.esp"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Mine.esp\n");
        return (GameData.Load(TestAmethyst.Profile(tree, "+Mine\n+Base\n")), cuirass, over);
    }
}
