// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

public sealed class ProjectFolderTests
{
    private static readonly FormKey Cuirass = FormKey.Factory("000801:Base.esm");
    private static readonly FormKey Boots = FormKey.Factory("000802:Base.esm");
    private static readonly FormKey Heavy = FormKey.Factory("06BBD2:Skyrim.esm");
    private static readonly FormKey List = FormKey.Factory("000803:Lists.esp");

    [Fact]
    public void RoundTripsEveryLayerWithItsActionsTheStackAndTheSettings()
    {
        using var tree = new TempTree();
        var path = tree.Path("Armor");
        ProjectAction[] actions =
        [
            new AddRule(new Rule(new AnyOf([new FormIs(Cuirass), new FormIs(Boots)]), [new HasTrait("vanilla:heavy")])),
            new AddRule(new Rule(new FormIs(Cuirass), [new HasTrait("outfit:AND_Bra", "outfit:suggest")])),
            new AddRule(new Rule(new FormIs(Boots), [new HasTrait("fis:Settings", "fis:suggest", new RuleReason(new RuleSource("Complex Sorter/Plugins/FIS2.ini", 295), "Rule <x> & \"y\""))])),
            new AddRule(new Rule(new FormIs(Boots), [new HasTrait("hhs:HeelHeight", "hhs:heels", Value: TraitValue.Of(0.1))])),
            new AddRule(new Rule(new FormIs(Cuirass), [new HasTrait("x:label", Value: TraitValue.Of("Rusty <x> & \"y\""))])),
            new AddRule(new Rule(new FormIs(Boots), [new HasTrait("x:label", Value: TraitValue.Of(""))])),
            new DismissSuggestion("outfit:suggest", "outfit:AND_Thong", [Cuirass, Boots]),
            new ReplaceRule(
                new Rule(new AnyOf([new FormIs(Cuirass), new FormIs(Boots)]), [new HasTrait("vanilla:heavy")]),
                [new Rule(new FormIs(Cuirass), [new HasTrait("vanilla:heavy")]), new Rule(new FormIs(Boots), [new NotTrait("vanilla:heavy")])]),
            new AddRule(new Edit(Cuirass, new AddKeyword(new KeywordForm(Heavy)))),
            new AddRule(new Edit(Cuirass, new AddKeyword(new RuntimeKeyword("SLA_Helmet")))),
            new AddRule(new Edit(Boots, new RemoveKeyword(new KeywordForm(Heavy)))),
            new AddRule(new Edit(Cuirass, new SetName("Rusty <Cuirass> & \"more\""))),
            new AddRule(new Edit(Cuirass, new AddNameTag(NameTagPosition.Suffix, "[H]"))),
            new AddRule(new Edit(List, new AddNamingRuleEntry(1, "[Pistol] & <x>", [new RuntimeKeyword("FIS_Tag2_Pistol")]))),
            new AddRule(new Edit(List, new AddNamingRuleEntry(0, "[Heavy]", [new KeywordForm(Heavy)]))),
            new AddRule(new Edit(List, new AddNamingRuleEntry(0, "[Any]", [new KeywordForm(Heavy), new RuntimeKeyword("Made")], Order: -2))),
            new AddRule(new Edit(List, new AddNamingRuleEntry(0, "[All]", [], Order: 1))),
            new AddRule(new Edit(Cuirass, new RenameObjectTemplates("Kellogg's <Pistol>", "[Pistol] Kellogg's <Pistol>"))),
            new AddRule(new Edit(Cuirass, new SetField(RecordField.Weight, 12.25))),
            new AddRule(new Edit(List, new DistributeItem(Cuirass, 5, 2))),
            new AddRule(new Edit(List, new AddToFormList(Boots))),
            new RemoveRule(new Edit(Cuirass, new SetField(RecordField.Weight, 12.25))),
            new CreateRecord("Location", FormKey.Factory("000800:PatchStudioProject.esp"), "PS_Den"),
            new SetFlag(FlagKind.Suspect, [Cuirass, Boots]),
            new SetFlag(FlagKind.None, [Boots]),
            new AddRule(new Rule(new RecordTypeIs("Armor"), [new AddKeyword(new KeywordForm(Heavy))], new RuleSource("Data/SKSE/Plugins/SkyPatcher/armor/Mod/a.ini", 3))),
        ];
        var built = Project.Of(actions[..^1]);
        RulesLayer[] layers =
        [
            built.Layers[0] with { Id = "a1", Name = "Hand <edits> & \"more\"" },
            new("k2", "Keywords", "kid", [((AddRule)actions[^1]).Rule], []),
            new("off", "Off", EspWriter.Id),
        ];
        var project = new Project(
            "Armor & <Co>", new ModlistIdentity(Mutagen.Bethesda.GameRelease.SkyrimSE, ModlistManager.Mo2, "Default", "Skyrim Main", "Skyrim: Main"),
            layers, [new LayerItem("a1"), new FolderItem("f", "Rules", [new LayerItem("k2"), new LayerItem("off", Enabled: false)])])
        {
            OutputNames = new Dictionary<string, string> { [EspWriter.Id] = "Armor Patch", ["kid"] = "Armor" },
            LowerRange = false,
            PluginsOnly = true,
            CacheBuildData = false,
            OutfitPrefix = "PS_",
            Ids = new IdRegistry(new Dictionary<uint, PartId> { [0x800] = new(0, 0x801) }, new Dictionary<string, PartId> { ["PS_Tag"] = new(1, 0x802) }),
            Flags = built.Flags,
            Dismissals = built.Dismissals,
        };

        ProjectFolder.Create(path, project);
        var loaded = ProjectFolder.Load(path).Unwrap();

        loaded.ReadOnly.ShouldBeFalse();
        loaded.Project.SameAs(project with { Layers = loaded.Project.Layers }).ShouldBeTrue();
        loaded.Project.Layers.Select(l => (l.Id, l.Name, l.Target, string.Join('|', l.Rules.Select(Describe)), string.Join('|', l.Created)))
            .ShouldBe(layers.Select(l => (l.Id, l.Name, l.Target, string.Join('|', l.Rules.Select(Describe)), string.Join('|', l.Created))), ignoreOrder: true);
        loaded.Project.Actions(TestOrder.Plain).Select(Describe).ShouldBe(project.Actions(TestOrder.Plain).Select(Describe));
        loaded.Project.Flags.ShouldBe(new Dictionary<FormKey, FlagKind> { [Cuirass] = FlagKind.Suspect });
        loaded.Project.Dismissals.Keys.ShouldBe([Cuirass, Boots], ignoreOrder: true);
        loaded.Project.Dismissals[Boots].ShouldBe(["outfit:AND_Thong"]);
        loaded.Project.Enabled(TestOrder.Plain).Select(l => l.Id).ShouldBe(["a1", "k2"]);
        Project[] different =
        [
            project with { Name = "Other" },
            project with { Modlist = null },
            project with { LowerRange = null },
            project with { PluginsOnly = false },
            project with { CacheBuildData = true },
            project with { OutfitPrefix = "" },
            project with { OutputNames = new Dictionary<string, string>() },
            project with { Ids = IdRegistry.Empty },
            project with { Stack = [new LayerItem("a1"), new LayerItem("k2"), new LayerItem("off", Enabled: false)] },
            project with { Layers = [layers[0], layers[1] with { Target = "spid" }, layers[2]] },
            project with { Layers = [layers[0] with { Rules = [.. layers[0].Rules.Skip(1)] }, layers[1], layers[2]] },
            project with { Layers = [layers[0] with { Created = [] }, layers[1], layers[2]] },
            project with { Flags = new Dictionary<FormKey, FlagKind>() },
            project with { Dismissals = new Dictionary<FormKey, IReadOnlySet<string>>() },
        ];
        different.ShouldAllBe(d => !project.SameAs(d));
    }

    [Fact]
    public void AGeneratedLayersContentIsKeptOnceUnderItsHashSharedByLayersGivingTheSameAndDroppedOnceNoLayerNamesIt()
    {
        using var tree = new TempTree();
        var path = tree.Path("Runs");
        var run = new LayerRun("x:rate", "2.1", new Dictionary<string, object>
        {
            ["mode"] = "Heavy & <light>",
            ["table"] = (IReadOnlyList<TableRow>)[new TableRow(["Iron", "10"]), new TableRow(["Steel", ""])],
        }, new DateTimeOffset(2026, 12, 15, 3, 4, 5, TimeSpan.Zero));
        Rule[] content = [Rule.For(new Edit(Cuirass, new SetField(RecordField.Weight, 4))), new Rule(new FormIs(Boots), [new HasTrait("vanilla:heavy")])];
        RulesLayer[] layers =
        [
            new("hand", "Hand", EspWriter.Id),
            new RulesLayer("r1", "Rate", EspWriter.Id, content, [new CreateRecord("Keyword", FormKey.Factory("000800:PatchStudioProject.esp"), "PS_Rated")]) { Run = run },
            new RulesLayer("r2", "Rate again", EspWriter.Id, content, [new CreateRecord("Keyword", FormKey.Factory("000800:PatchStudioProject.esp"), "PS_Rated")]) { Run = run with { Ran = run.Ran.AddHours(1), AllRecords = true, Unfollowed = new HashSet<string> { "Survival", "Item type" } } },
        ];
        var project = new Project("Runs", null, layers, [.. layers.Select(l => new LayerItem(l.Id))]);

        ProjectFolder.Create(path, project);

        var runs = Directory.GetFiles(Path.Combine(path, "runs"));
        runs.ShouldHaveSingleItem().ShouldEndWith(LayerXml.ContentHash(layers[1]) + ".xml");
        File.ReadAllText(Path.Combine(path, "layers", "r1.xml")).ShouldNotContain("<rules");
        var loaded = ProjectFolder.Load(path).Unwrap().Project;
        loaded.SameAs(project).ShouldBeTrue();
        loaded.Layers.Single(l => l.Id == "r1").Run.ShouldBe(run);
        loaded.Layers.Single(l => l.Id == "r2").Run.ShouldBe(layers[2].Run);
        loaded.Layers.Single(l => l.Id == "r2").Run!.AllRecords.ShouldBeTrue();
        loaded.Layers.Single(l => l.Id == "r2").Run!.Unfollowed.ShouldBe(["Item type", "Survival"], ignoreOrder: true);
        loaded.Layers.Single(l => l.Id == "r1").Run!.Unfollowed.ShouldBeEmpty();
        loaded.Layers.Single(l => l.Id == "hand").Run.ShouldBeNull();
        project.SameAs(project with { Layers = [layers[0], layers[1] with { Run = run with { Version = "2.2" } }, layers[2]] }).ShouldBeFalse();
        project.SameAs(project with { Layers = [layers[0], layers[1] with { Run = run with { AllRecords = true } }, layers[2]] }).ShouldBeFalse();
        project.SameAs(project with { Layers = [layers[0], layers[1], layers[2] with { Run = layers[2].Run! with { Unfollowed = new HashSet<string> { "Survival" } } }] }).ShouldBeFalse();

        var rerun = LayerOperations.Rerun(project, "r1", [content[0]], [], run with { Ran = run.Ran.AddDays(1) });
        ProjectFolder.Save(path, rerun with { Layers = [.. rerun.Layers.Where(l => l.Id != "r2")], Stack = [new LayerItem("hand"), new LayerItem("r1")] });
        Directory.GetFiles(Path.Combine(path, "runs")).ShouldHaveSingleItem().ShouldNotBe(runs[0]);
        ProjectFolder.Load(path).Unwrap().Project.Layers.Single(l => l.Id == "r1").Rules.ShouldHaveSingleItem();
        File.Delete(Directory.GetFiles(Path.Combine(path, "runs"))[0]);
        ProjectFolder.Load(path).TryGet(out _, out var missing).ShouldBeFalse();
        missing.ShouldBeOfType<UnreadablePart>().Part.ShouldBe(DocumentPart.ProjectLayer);
    }

    [Fact]
    public void CreatingMakesTheFolderAndWritesTheProjectInto()
    {
        using var tree = new TempTree();
        var path = tree.Path("new/Plate Armor");
        var project = Project.Of([new AddRule(new Edit(Cuirass, new SetName("Plate")))], "Plate Armor");

        ProjectFolder.Create(path, project);

        ProjectFolder.IsProject(path).ShouldBeTrue();
        var loaded = ProjectFolder.Load(path).Unwrap().Project;
        loaded.Name.ShouldBe("Plate Armor");
        loaded.Layers.ShouldHaveSingleItem().Rules.ShouldHaveSingleItem().Changes.ShouldBe([new SetName("Plate")]);
    }

    [Fact]
    public void CreatingInAFolderHoldingAnythingIsRefusedAndWritesNothing()
    {
        using var tree = new TempTree();
        tree.File("busy/notes.txt", "mine");
        Directory.CreateDirectory(tree.Path("other/empty"));
        var project = Project.New("Plate Armor", null);

        foreach (var folder in new[] { tree.Path("busy"), tree.Path("other") })
        {
            var before = Directory.GetFileSystemEntries(folder, "*", SearchOption.AllDirectories);

            Should.Throw<ProblemException>(() => ProjectFolder.Create(folder, project)).Problem.ShouldBe(new NotEmpty(folder));

            Directory.GetFileSystemEntries(folder, "*", SearchOption.AllDirectories).ShouldBe(before);
        }
    }

    [Fact]
    public void SavingIntoAFolderNoLongerHoldingTheProjectIsRefusedAndWritesNothing()
    {
        using var tree = new TempTree();
        var project = Project.Of([new AddRule(new Edit(Cuirass, new SetName("Plate")))], "Plate Armor");
        var edited = Project.Of([new AddRule(new Edit(Cuirass, new SetName("Steel")))], "Plate Armor");
        var (moved, deleted, emptied) = (tree.Path("moved"), tree.Path("deleted"), tree.Path("emptied"));
        foreach (var folder in new[] { moved, deleted, emptied })
        {
            ProjectFolder.Create(folder, project);
        }
        Directory.Move(moved, tree.Path("elsewhere"));
        Directory.Delete(deleted, recursive: true);
        File.Delete(Path.Combine(emptied, ProjectFolder.ManifestFile));
        var elsewhere = Directory.GetFileSystemEntries(tree.Path("elsewhere"), "*", SearchOption.AllDirectories).Length;
        var left = Directory.GetFileSystemEntries(emptied, "*", SearchOption.AllDirectories);

        foreach (var folder in new[] { moved, deleted, emptied })
        {
            Should.Throw<ProblemException>(() => ProjectFolder.Save(folder, edited)).Problem.ShouldBe(new ProjectFolderGone(folder));
        }

        (Directory.Exists(moved), Directory.Exists(deleted)).ShouldBe((false, false));
        Directory.GetFileSystemEntries(emptied, "*", SearchOption.AllDirectories).ShouldBe(left);
        Directory.GetFileSystemEntries(tree.Path("elsewhere"), "*", SearchOption.AllDirectories).Length.ShouldBe(elsewhere);
        ProjectFolder.Load(tree.Path("elsewhere")).Unwrap().Project.Layers.Single().Rules.Single().Changes.ShouldBe([new SetName("Plate")]);
    }

    [Fact]
    public void ANameWithAControlCharacterIsSavedAsValidXmlAndReadBackExactly()
    {
        using var tree = new TempTree();
        var path = tree.Path("project");
        var project = Project.Of([new AddRule(new Edit(Cuirass, new SetName("[Mod] Minuteman\u001D (CC)")))], "Names");

        ProjectFolder.Create(path, project);
        var loaded = ProjectFolder.Load(path).Unwrap();

        System.Xml.Linq.XDocument.Load(Path.Combine(path, "layers", Project.FirstLayer + ".xml")).Root.ShouldNotBeNull();
        loaded.Project.Layers.ShouldHaveSingleItem().Rules.ShouldHaveSingleItem().Changes.ShouldBe([new SetName("[Mod] Minuteman\u001D (CC)")]);
    }

    [Fact]
    public void ANewerFolderIsReadOnlySkipsWhatItCannotReadAndIsNotWrittenOver()
    {
        using var tree = new TempTree();
        var path = tree.Path("New");
        tree.File("New/project.xml", """
            <project xmlns="urn:patchstudio:project" id="7d1e8a52-0c55-4f0e-9a51-5b2d3c4e6f70" version="9" name="New"><modlist release="FutureGame" manager="Mo2" name="Next"/>
              <stack><layer id="1"/><future/></stack>
            </project>
            """);
        tree.File("New/layers/1.xml", """
            <layer xmlns="urn:patchstudio:project" version="9" id="1" name="L" target="esp"><rules><future/></rules><future/></layer>
            """);
        tree.File("New/annotations.xml", """
            <annotations xmlns="urn:patchstudio:project" version="9"><flag record="000801:Base.esm" kind="Done"/><flag record="000802:Base.esm" kind="Future"/><future/></annotations>
            """);

        var loaded = ProjectFolder.Load(path).Unwrap();

        loaded.ReadOnly.ShouldBeTrue();
        loaded.Project.Modlist.ShouldBeNull();
        loaded.Project.Stack.ShouldBe([new LayerItem("1")]);
        loaded.Project.Layers.ShouldHaveSingleItem().Rules.ShouldBeEmpty();
        loaded.Project.Flags.ShouldBe(new Dictionary<FormKey, FlagKind> { [Cuirass] = FlagKind.Done });
        Should.Throw<ProblemException>(() => ProjectFolder.Save(path, loaded.Project)).Problem.ShouldBeOfType<WrittenByNewer>();
    }

    [Fact]
    public void ANewerLayerOrIdsFileMakesTheProjectReadOnlyAndRefusesTheWholeSave()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        ProjectFolder.Create(path, Project.Of([]));
        var manifest = File.ReadAllText(tree.Path("P/project.xml"));
        tree.File("P/ids.xml", """<ids xmlns="urn:patchstudio:project" version="9"><keywords><keyword editorId="PS_Tag" part="0" id="FFFFFF"/><keyword editorId="ps_tag" part="0" id="FFFFFE"/><keyword editorId="PS_Bad" part="0" id="xyz"/></keywords><future/></ids>""");

        var loaded = ProjectFolder.Load(path).Unwrap();

        loaded.ReadOnly.ShouldBeTrue();
        loaded.Project.Ids.Keywords.ShouldBe(new Dictionary<string, PartId> { ["PS_Tag"] = new(0, 0xFFFFFF) });
        Should.Throw<ProblemException>(() => ProjectFolder.Save(path, loaded.Project with { Name = "Changed" })).Problem.ShouldBeOfType<WrittenByNewer>();
        File.ReadAllText(tree.Path("P/project.xml")).ShouldBe(manifest);
    }

    [Fact]
    public void SavingRemovesTheFilesOfLayersTheProjectNoLongerHoldsAndAStackedLayerWithoutAFileIsAProblem()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        var two = new Project("P", null, [new RulesLayer("a", "A", EspWriter.Id), new RulesLayer("b", "B", "kid")], [new LayerItem("a"), new LayerItem("b")]);

        ProjectFolder.Create(path, two);
        Directory.GetFiles(tree.Path("P/layers")).Select(Path.GetFileName).ShouldBe(["a.xml", "b.xml"], ignoreOrder: true);
        ProjectFolder.Save(path, two with { Layers = [two.Layers[0]], Stack = [new LayerItem("a")] });

        Directory.GetFiles(tree.Path("P/layers")).Select(Path.GetFileName).ShouldBe(["a.xml"]);
        File.Delete(tree.Path("P/layers/a.xml"));
        ProjectFolder.Load(path).Problem.ShouldBe(new UnreadablePart(tree.Path("P/layers/a.xml"), DocumentPart.ProjectLayer));
    }

    [Fact]
    public void OutputsThatDoNotReadInANewerManifestAreSkippedAndTheFirstOfARepeatKept()
    {
        using var tree = new TempTree();
        tree.File("New/project.xml", """
            <project xmlns="urn:patchstudio:project" id="7d1e8a52-0c55-4f0e-9a51-5b2d3c4e6f70" version="9" name="New">
              <outputs><output target="kid" name="First"/><output target="kid" name="Second"/><output name="NoTarget"/></outputs>
              <stack/>
            </project>
            """);

        ProjectFolder.Load(tree.Path("New")).Unwrap().Project.OutputNames.ShouldBe(new Dictionary<string, string> { ["kid"] = "First" });
    }

    [Theory]
    [InlineData("""<project xmlns="urn:patchstudio:project" id="7d1e8a52-0c55-4f0e-9a51-5b2d3c4e6f70" version="0" name="P"><modlist release="NotAGame" manager="Mo2" name="M"/><stack/></project>""", null)]
    [InlineData("""<project xmlns="urn:patchstudio:project" id="7d1e8a52-0c55-4f0e-9a51-5b2d3c4e6f70" version="0" name="P"/>""", null)]
    [InlineData("""<project xmlns="urn:patchstudio:project" id="7d1e8a52-0c55-4f0e-9a51-5b2d3c4e6f70" version="0"><stack/></project>""", null)]
    [InlineData("""<project xmlns="urn:patchstudio:project" id="7d1e8a52-0c55-4f0e-9a51-5b2d3c4e6f70" version="0" name="P"><outputs><output target="kid" name="A"/><output target="kid" name="B"/></outputs><stack/></project>""", null)]
    [InlineData("""<project xmlns="urn:patchstudio:project" id="7d1e8a52-0c55-4f0e-9a51-5b2d3c4e6f70" version="0" name="P"><stack><layer id="1"/></stack></project>""", null)]
    [InlineData("""<project xmlns="urn:patchstudio:project" id="7d1e8a52-0c55-4f0e-9a51-5b2d3c4e6f70" version="0" name="P"><stack><layer id="1"/></stack></project>""",
        """<layer xmlns="urn:patchstudio:project" version="0" id="1" name="L" target="esp"><rules><rule><form form="000801:Base.esm"/><changes><hasTrait trait="noqualifier"/></changes></rule></rules></layer>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" id="7d1e8a52-0c55-4f0e-9a51-5b2d3c4e6f70" version="0" name="P"><stack><layer id="1"/></stack></project>""",
        """<layer xmlns="urn:patchstudio:project" version="0" id="1" name="L" target="esp"><rules><addRule><form form="000801:Base.esm"/><changes><addKeyword keyword="000800:Base.esm"/></changes></addRule></rules></layer>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" id="7d1e8a52-0c55-4f0e-9a51-5b2d3c4e6f70" version="0" name="P"><stack><layer id="1"/></stack></project>""",
        """<layer xmlns="urn:patchstudio:project" version="0" id="2" name="L" target="esp"><rules/></layer>""")]
    [InlineData("""<modlists xmlns="urn:patchstudio:modlists" version="0"/>""", null)]
    public void RejectsWhatIsNotAProject(string manifest, string? layer)
    {
        using var tree = new TempTree();
        tree.File("bad/project.xml", manifest);
        if (layer is not null)
        {
            tree.File("bad/layers/1.xml", layer);
        }

        ProjectFolder.Load(tree.Path("bad")).Problem.ShouldNotBeNull();
    }

    [Fact]
    public void AProjectsZipUnpacksIntoANewFolderAsTheSameProjectButNotIntoOneHoldingOtherFiles()
    {
        using var tree = new TempTree();
        var project = new Project("Zipped", null, [new RulesLayer("a", "A", "kid", [Rule.For(new Edit(Cuirass, new AddKeyword(new KeywordForm(Heavy))))], [new CreateRecord("Location", FormKey.Factory("000800:PatchStudioProject.esp"), "PS_Den")])], [new LayerItem("a")])
        {
            Ids = new IdRegistry(new Dictionary<uint, PartId> { [0x800] = new(0, 0x801) }, new Dictionary<string, PartId> { ["PS_Tag"] = new(1, 0x802) }),
        };
        var zip = tree.Path("Zipped" + ProjectArchive.Extension);
        tree.File("busy/other.txt", "mine");

        ProjectArchive.Export(project, zip);
        var unpacked = ProjectArchive.Import(zip, tree.Path("unpacked")).Unwrap();

        unpacked.ReadOnly.ShouldBeFalse();
        unpacked.Project.SameAs(project).ShouldBeTrue();
        ProjectFolder.IsProject(tree.Path("unpacked")).ShouldBeTrue();
        ProjectArchive.Import(zip, tree.Path("busy")).Problem.ShouldBe(new NotEmpty(tree.Path("busy")));
        ProjectArchive.Import(tree.File("notazip" + ProjectArchive.Extension, "plain text"), tree.Path("fresh")).Problem.ShouldBeOfType<NotWellFormed>();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AZipThatDoesNotUnpackWholeLeavesTheFolderAsItWasForAnotherTry(bool folderExists)
    {
        using var tree = new TempTree();
        var good = tree.Path("Good.zip");
        ProjectArchive.Export(new Project("Zipped", null, [new RulesLayer("a", "A", "kid")], [new LayerItem("a")]), good);
        var broken = tree.Path("Broken.zip");
        Zipped(broken, "first.txt", "layers/a.xml");
        var folder = tree.Path("project");
        if (folderExists)
        {
            Directory.CreateDirectory(folder);
        }
        // the second file's own header, read only once the first is unpacked
        var bytes = File.ReadAllBytes(broken);
        bytes[bytes.AsSpan().LastIndexOf("PK\x03\x04"u8)] = 0;
        File.WriteAllBytes(broken, bytes);

        ProjectArchive.Import(broken, folder).Problem.ShouldBeOfType<NotWellFormed>();

        Directory.Exists(folder).ShouldBe(folderExists);
        ProjectFolder.Fresh(folder).ShouldBeTrue();
        ProjectArchive.Import(good, folder).Problem.ShouldBeNull();
    }

    [Fact]
    public void AZipHoldingNoProjectLeavesNothingInTheFolder()
    {
        using var tree = new TempTree();
        Zipped(tree.Path("Mod.zip"), "readme.txt", "meshes/a.nif");

        ProjectArchive.Import(tree.Path("Mod.zip"), tree.Path("project")).Problem.ShouldBeOfType<NotAProject>();

        Directory.Exists(tree.Path("project")).ShouldBeFalse();
    }

    private static void Zipped(string zip, params string[] files)
    {
        using var archive = ZipFile.Open(zip, ZipArchiveMode.Create);
        foreach (var file in files)
        {
            using var writer = new StreamWriter(archive.CreateEntry(file, CompressionLevel.NoCompression).Open());
            writer.Write($"text of {file}");
        }
    }

    [Fact]
    public void RoundTripsARuleWithEveryFilterAndChange()
    {
        using var tree = new TempTree();
        var path = tree.Path("Rules");
        var rule = new Rule(
            new AllOf(
            [
                new RecordTypeIs("Armor"),
                new AnyOf([new FormIs(Cuirass), new DefinedIn("Base.esm", TextCase.AsciiInsensitive), new IsDeleted()]),
                new Negated(new HasKeyword(new RuntimeKeyword("SLA_Bra"))),
                new EffectHasKeyword(new KeywordForm(Heavy)),
                new TextMatches(TextSource.KeywordEditorIds, TextMatch.Contains, "Iron <&>", TextCase.Exact),
                new InRange(RecordField.Weight, null, 12.5),
                new InRange(RecordField.Value, 3, null),
                new HasBipedSlot(32),
                new InList(RecordList.Factions, Heavy),
                new LinksTo(RecordLink.Class, Boots),
                new TraitIs(RecordTrait.ArmorType, "HeavyArmor"),
                new Chance(12.5),
                new FrameworkFilter("skypatcher", "filterByModels", "a\\b.nif"),
                new LinkedRecord(RecordLink.Race, "Race", new HasKeyword(new KeywordForm(Heavy))),
                new AllOf([]),
                new AnyOf([]),
            ]),
            [
                new AddKeyword(new KeywordForm(Heavy)),
                new RemoveKeyword(new RuntimeKeyword("SLA_Bra")),
                new SetName("Plate"),
                new SetDescription("Worn by \"the\" <guard>\nof Whiterun"),
                new SetText(RecordText.ActivateText, "<font face='$Iconographia'>G</font> Mine"),
                new SetText(RecordText.ResponseText, "Hello\nthere", 2),
                new AddNameTag(NameTagPosition.Prefix, "[H]"),
                new SetField(RecordField.Weight, 1.5),
                new AddToField(RecordField.Value, -3),
                new MultiplyField(RecordField.ArmorRating, 1.25),
                new AddToField(RecordField.Damage, 1.5, new WholeResult(MidpointRounding.ToZero, 0, 65535, Rejects: true)),
                new MultiplyField(RecordField.ArmorRating, 1.1, new WholeResult(MidpointRounding.ToNegativeInfinity, 0, 4294967295, Snaps: true, PerOne: 100)),
                new SetLink(RecordLink.Location, Boots),
                new SetLink(RecordLink.Location, null),
                new SetLink(RecordLink.ParentLocation, Boots),
                new SetLink(RecordLink.Ammo, Boots),
                new SetLink(RecordLink.SkyRegion, null),
                new SetLink(RecordLink.AttachPoint, Heavy),
                new AddAttachParentSlot(Heavy),
                new AddObjectModProperty(new ObjectModProperty("Ammo", ObjectModValueType.FormInt, ObjectModFunction.Set, Form: Boots)),
                new RemoveObjectModProperty(new ObjectModProperty("AttackDamage", ObjectModValueType.Number, ObjectModFunction.MultAndAdd, 0.25, 0.5)),
                new SwapObjectModPropertyForm(Boots, Heavy),
                new ReplaceLinks(Boots, Heavy),
                new DropObjectModProperties("Ammo"),
                new DropObjectModProperties(null, Boots),
                new DropObjectModProperties(null, Heavy, Pair: true),
                new AddEffect(Boots, 0.1f, 5, -2, First: true),
                new AddEffect(Heavy, 25, 0, 60),
                new RemoveEffect(Boots),
                new ClearEffects(),
                new SetEffectValues(Boots, null, 15, null, 1.7f),
                new SetEffectValues(null, 3.33f, null, 300),
                new AddToEffectValues(Heavy, -1.5f, null, 10),
                new SetIngredient(Boots, 3),
                new RemoveIngredient(Heavy),
                new AddCondition(new RecordCondition("GetGlobalValue", Boots, "GreaterThanOrEqualTo", null, Heavy, Or: true), First: true),
                new AddCondition(new RecordCondition("GetCurrentTime", null, "LessThan", 6.5)),
                new AddCondition(new RecordCondition("GetItemCount", Boots, "EqualTo", 0, Or: true, RunOn: "Reference", Reference: Heavy)),
                new RemoveCondition(new RecordCondition("HasPerk", Heavy, "EqualTo", 1)),
                new RemoveAttachParentSlot(Boots),
                new SetRecordFlag(RecordFlagKind.PublicArea, true),
                new SetRecordFlag(RecordFlagKind.ShowSky, false),
                new SetField(RecordField.WaterHeight, -10.5),
                new SetField(RecordField.ActionPointCost, 25),
                new AddBipedSlot(52),
                new RemoveBipedSlot(61),
                new DistributeItem(Boots, 1, 40000),
                new DistributeItem(Boots, 3, 1, Once: true, ChanceNone: 25),
                new RemoveItem(Boots),
                new RemoveItem(Boots, 2, 5, 1, null),
                new RemoveItem(Boots, First: true),
                new ClearItems(),
                new AddToFormList(Boots),
                new AddToFormList(Boots, new FormListEntry(List, Heavy)),
                new RemoveFromFormList(Boots),
                new AddEntry(RecordList.Factions, Boots, 2),
                new RemoveEntry(RecordList.Spells, Boots),
                new FrameworkAction("robco", "fullName", "~Plate~"),
                new HasTrait("sakr:Heavy"),
                new HasTrait("sakr:Heavy", "sakr:Armor"),
                new NotTrait("sakr:Heavy"),
                new SetStatRange(NpcStat.Health, new StatRange(0.1, 1.0 / 3, 0.65, 1.2)),
                new SetStatRange(NpcStat.RadResist, new StatRange(-5, 40)),
                new SetStatRange(NpcStat.Scale, new StatRange(0.9, 1.1, Enabled: false)),
            ]);
        ProjectFolder.Create(path, Project.Of([new AddRule(rule)]));

        ProjectFolder.Load(path).Unwrap().Project.Layers.ShouldHaveSingleItem().Rules.ShouldBe([rule]);
    }

    // actions hold lists, so compare their contents rather than the records
    private static string Describe(ProjectAction action) => action switch
    {
        AddRule a => $"add {Describe(a.Rule)}",
        RemoveRule a => $"undo {Describe(a.Rule)}",
        CreateRecord a => $"create {a.RecordType} {a.Record} {a.EditorId}",
        ReplaceRule a => $"replace {Describe(a.Old)} with {string.Join(';', a.New.Select(Describe))}",
        ApplyTrait or RemoveTrait or DismissSuggestion or RestoreKeyword or RemoveRecord or MaskEdits or AcknowledgeFindings => throw new System.Diagnostics.UnreachableException(),
        SetFlag a => $"flag {a.Flag} {string.Join(',', a.Records)}",
    };

    private static string Describe(Rule rule) =>
        $"{rule.Source} {(rule.Filter is AnyOf any ? $"any of {string.Join(',', any.Filters)}" : rule.Filter.ToString())} {string.Join(',', rule.Changes)}";
}
