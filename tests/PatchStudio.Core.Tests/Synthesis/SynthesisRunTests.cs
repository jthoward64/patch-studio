// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Synthesis;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Synthesis;

/// <summary>A Synthesis patcher built from source, run in process on a modlist, its output a generated layer.</summary>
public sealed class SynthesisRunTests
{
    [Fact]
    public void APatcherBuiltAgainstTheHostsVersionsRunsInProcessAndItsOutputBecomesALayerWhoseCreatedRecordsKeepTheirFormKeysOnARerun()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        (cuirass.Name, cuirass.Weight, cuirass.EnchantmentAmount) = ("Iron Cuirass", 10, 1);
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var session = new ProjectSession(data, Project.New("P", null), tree.Path("project"), []);

        var built = PatcherBuild.Build(FixturePatchers.Folder("SynthesisFixture"), "SynthesisFixture.csproj", tree.Path("builds"), cancel: TestContext.Current.CancellationToken);
        PatcherBuild.Build(FixturePatchers.Folder("SynthesisFixture"), "SynthesisFixture.csproj", tree.Path("builds"), cancel: TestContext.Current.CancellationToken).ShouldBe(built);
        (IReadOnlyList<ProjectAction> Actions, IReadOnlyList<Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter> Stored) RunOnce(string folder, IReadOnlyDictionary<string, FormKey> kept)
        {
            using var patcher = PatcherAssembly.Load(built);
            patcher.SettingsTypes.ShouldHaveSingleItem().Name.ShouldBe("Settings");
            patcher.Settle(type =>
            {
                var settings = System.Activator.CreateInstance(type)!;
                type.GetProperty("Factor")!.SetValue(settings, 3f);
                return settings;
            });
            using var modlist = ModlistFolder.Mount(data, [], tree.Dir(folder), tree.Dir(folder + "-written"));
            using var output = SynthesisRun.Run(
                patcher, data, modlist.Folder, tree.Path(folder), new StableAllocator(kept, new HashSet<uint>(), 0x800), cancel: TestContext.Current.CancellationToken);
            return SynthesisContent.Of(output, GameRelease.SkyrimSE);
        }

        var (actions, stored) = RunOnce("run1", new Dictionary<string, FormKey>());

        var created = actions.OfType<CreateRecord>().ShouldHaveSingleItem();
        (created.RecordType, created.EditorId, created.Record.ModKey).ShouldBe(("Keyword", "FixtureKeyword", ProjectRecords.Plugin));
        actions.OfType<AddRule>().SelectMany(a => a.Rule.Changes).ShouldContain(new SetField(RecordField.Weight, 30));
        actions.OfType<AddRule>().SelectMany(a => a.Rule.Changes).ShouldContain(new CarryField("EnchantmentAmount"));
        stored.Select(r => r.FormKey).ShouldContain(cuirass.FormKey);
        var run = new LayerRun("synthesis:fixture", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch);
        session.Generate("s", new GeneratedStep("Fixture", EspWriter.Id, run, actions) { Carried = stored });
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");
        using (var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE))
        {
            var armor = written.Armors.Single();
            (armor.Weight, armor.EnchantmentAmount, armor.Name?.String).ShouldBe((30f, (ushort)9, "Iron Cuirass"));
            written.Keywords.ShouldHaveSingleItem().EditorID.ShouldBe("FixtureKeyword");
        }

        var kept = session.Project.Layers.Single(l => l.Id == "s").Created.ToDictionary(c => c.EditorId, c => c.Record);
        RunOnce("run2", kept).Actions.OfType<CreateRecord>().ShouldHaveSingleItem().Record.ShouldBe(created.Record);
    }

    [Fact]
    public void APatcherFromAGitRepositoryRunsOnItsSettingsAsJsonIntoALayerThatKnowsItsSourceAndRunsAgainInPlace()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        (cuirass.Name, cuirass.Weight) = ("Iron Cuirass", 10);
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var session = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), Project.New("P", null), tree.Path("project"), [], options: SessionOptions.Default);
        var repository = tree.Path("repo");
        CopyFolder(FixturePatchers.Folder("SynthesisFixture"), repository);
        foreach (var git in new[] { "init -q", "-c user.email=t@t -c user.name=t add -A", "-c user.email=t@t -c user.name=t commit -q -m fixture" })
        {
            using var run = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("git", $"-C {repository} {git}"))!;
            run.WaitForExit();
            run.ExitCode.ShouldBe(0, git);
        }
        var (layers, runner) = (new SynthesisLayers(tree.Path("cache")), new ToolRunner(session, tree.Path("cache")));
        var source = new PatcherSource(repository, null, "SynthesisFixture.csproj", null, "Fixture");

        using (var patcher = layers.Prepare(source, cancel: TestContext.Current.CancellationToken))
        {
            patcher.Version.Length.ShouldBe(40);
            var defaults = SynthesisLayers.SettingsOf(patcher);
            defaults.ShouldContain("\"Factor\": 2.0");
            using var tool = new SynthesisTool(patcher, defaults.Replace("2.0", "4.0", StringComparison.Ordinal));
            var step = runner.Run(tool, cancel: TestContext.Current.CancellationToken).Step();
            step.Actions.OfType<AddRule>().SelectMany(a => a.Rule.Changes).ShouldContain(new SetField(RecordField.Weight, 40));
            using (step.Hold())
            {
                session.Generate("s", step);
            }
        }
        var layer = session.Project.Layers.Single(l => l.Id == "s");
        SynthesisLayers.CurrentVersion(layer.Run!, tree.Path("cache")).ShouldBe(layer.Run!.Version);
        var again = SynthesisLayers.SourceOf(layer).ShouldNotBeNull();
        (again.Repository, again.Project, again.Name).ShouldBe((repository, "SynthesisFixture.csproj", "Fixture"));
        using (var patcher = layers.Prepare(again, cancel: TestContext.Current.CancellationToken))
        {
            var settings = SynthesisLayers.SettingsOf(patcher, (string)layer.Run!.Settings["settings"]);
            settings.ShouldContain("\"Factor\": 4.0");
            using var tool = new SynthesisTool(patcher, settings.Replace("4.0", "5.0", StringComparison.Ordinal));
            session.Rerun("s", runner.Run(tool, "s", cancel: TestContext.Current.CancellationToken).Step());
        }
        session.Replay.AllOn[cuirass.FormKey].Select(e => e.Edit.Change).ShouldContain(new SetField(RecordField.Weight, 50));
        session.Project.Layers.Single(l => l.Id == "s").Created.ShouldHaveSingleItem().Record.ShouldBe(layer.Created.Single().Record);
    }

    [Fact]
    public void ALayerAPatcherMakesStartsFromThePluginLayersBelowTakesNoneOfTheirEditsAgainKeepsTheFilesItWritesAndGoesStaleOnAnEditBelowOrANewSource()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        (cuirass.Name, cuirass.Weight) = ("Iron Cuirass", 10);
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        var real = tree.File($"{mods}/Base/textures/base.dds", "base");
        tree.File($"{mods}/Base/textures/gone.dds", "gone");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var cache = tree.Path("cache");
        var hand = Project.Of(
        [
            new AddRule(new Edit(cuirass.FormKey, new SetName("Hand Cuirass"))),
            new AddRule(new Edit(cuirass.FormKey, new SetField(RecordField.Weight, 20))),
            new AddRule(new Edit(cuirass.FormKey, new AddKeyword(new RuntimeKeyword("PS_Hand")))),
        ]);
        var session = new ProjectSession(
            GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), hand, tree.Path("project"), [], options: SessionOptions.Default with { Tools = _ => new LayerTool(r => SynthesisLayers.CurrentVersion(r, cache)) });
        var source = tree.Path("patcher");
        CopyFolder(FixturePatchers.Folder("SynthesisFixture"), source);
        var (layers, runner) = (new SynthesisLayers(cache), new ToolRunner(session, cache));

        using (var patcher = layers.Prepare(new PatcherSource(null, source, "SynthesisFixture.csproj", null, "Fixture"), cancel: TestContext.Current.CancellationToken))
        {
            patcher.WritesToDisk.ShouldBeTrue();
            var settings = SynthesisLayers.SettingsOf(patcher).Replace("\"Touch\": \"\"", "\"Touch\": \"textures/base.dds\"", StringComparison.Ordinal)
                .Replace("\"Delete\": \"\"", "\"Delete\": \"textures/gone.dds\"", StringComparison.Ordinal).Replace("\"Windows\": false", "\"Windows\": true", StringComparison.Ordinal);
            IReadOnlyList<string> changed = [];
            using var tool = new SynthesisTool(patcher, settings);
            var output = runner.Run(tool, changed: c => changed = c, cancel: TestContext.Current.CancellationToken);
            var step = output.Step();
            changed.ShouldBeEmpty();
            output.Deleted.ShouldBe(["textures/gone.dds"]);
            (File.ReadAllText(real), File.ReadAllText(tree.Path($"{mods}/Base/textures/gone.dds"))).ShouldBe(("base", "gone"));
            SynthesisLayers.Writes(step.Run).ShouldBeTrue();
            var changes = step.Actions.OfType<AddRule>().SelectMany(a => a.Rule.Changes).ToList();
            changes.ShouldContain(new SetField(RecordField.Weight, 40));
            changes.ShouldNotContain(new SetName("Hand Cuirass"));
            changes.ShouldNotContain(c => c is AddKeyword);
            step.Actions.OfType<CreateRecord>().Select(c => c.EditorId).ShouldBe(["FixtureKeyword"]);
            step.Files.Texts().ShouldBe(
                new Dictionary<string, string> { ["PatchStudioFixture/written.txt"] = "Factor 2", ["textures/base.dds"] = "basetouched", ["SKSE/Plugins/windows.json"] = "basetouched" }, ignoreOrder: true);
            using (step.Hold())
            {
                session.Generate("s", step);
            }
        }
        Directory.EnumerateFileSystemEntries(Path.Combine(cache, "runs")).ShouldBeEmpty();

        session.StalenessOf("s").Stale.ShouldBeFalse();
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out").Problems.ShouldBeEmpty();
        File.ReadAllText(tree.Path("out/PatchStudioFixture/written.txt")).ShouldBe("Factor 2");
        using (var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE))
        {
            var armor = written.Armors.Single();
            (armor.Weight, armor.Name?.String).ShouldBe((40f, "Hand Cuirass"));
            armor.Keywords!.Select(k => written.Keywords.Single(w => w.FormKey == k.FormKey).EditorID).ShouldBe(["PS_Hand"]);
        }
        ProjectFolder.Create(tree.Path("p.patchstudio"), session.Project);
        var reloaded = ProjectFolder.Load(tree.Path("p.patchstudio")).Unwrap().Project.Layers.Single(l => l.Id == "s");
        reloaded.Files.List.Keys.ShouldBe(["PatchStudioFixture/written.txt", "SKSE/Plugins/windows.json", "textures/base.dds"], ignoreOrder: true);
        reloaded.Carried.Count.ShouldBe(session.Project.Layers.Single(l => l.Id == "s").Carried.Count);

        File.AppendAllText(Path.Combine(source, "Program.cs"), "\n");
        SpinWait.SpinUntil(() => session.StalenessOf("s").Stale, TimeSpan.FromSeconds(10));
        session.StalenessOf("s").Reasons.ShouldBe([StaleReason.Generator]);
        session.Activate(Project.FirstLayer);
        session.Do([new AddRule(new Edit(cuirass.FormKey, new SetField(RecordField.Weight, 25)))]);
        session.StalenessOf("s").Reasons.ShouldBe([StaleReason.Generator, StaleReason.Records]);
    }

    [Fact]
    public void APatcherThatPinsAnOlderPackageThanTheHostsSynthesisNeedsBuildsAndRuns()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("IronCuirass").Name = "Iron Cuirass";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var source = tree.Path("patcher");
        CopyFolder(FixturePatchers.Folder("SynthesisCleanFixture"), source);
        var project = Path.Combine(source, "SynthesisCleanFixture.csproj");
        File.WriteAllText(project, File.ReadAllText(project).Replace("</ItemGroup>", "<PackageReference Include=\"Newtonsoft.Json\" Version=\"13.0.3\" /></ItemGroup>", StringComparison.Ordinal));
        var program = Path.Combine(source, "Program.cs");
        File.WriteAllText(program, File.ReadAllText(program).Replace("\"Clean\";", "Newtonsoft.Json.JsonConvert.DeserializeObject<string>(\"'Pinned'\");", StringComparison.Ordinal));

        using var patcher = PatcherAssembly.Load(PatcherBuild.Build(source, "SynthesisCleanFixture.csproj", tree.Path("builds"), cancel: TestContext.Current.CancellationToken));
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        using var modlist = ModlistFolder.Mount(data, [], tree.Dir("run"), tree.Dir("written"));
        using var output = SynthesisRun.Run(
            patcher, data, modlist.Folder, tree.Path("run"), new StableAllocator(new Dictionary<string, FormKey>(), new HashSet<uint>(), 0x800),
            cancel: TestContext.Current.CancellationToken);

        SynthesisContent.Of(output, GameRelease.SkyrimSE).Actions.OfType<AddRule>().SelectMany(a => a.Rule.Changes).ShouldContain(new SetName("Pinned"));
    }

    [Fact]
    public void APatcherWithNoCallThatWritesFilesIsNotMarkedAndItsBuildKeepsTheAnswer()
    {
        using var tree = new TempTree();
        var built = PatcherBuild.Build(FixturePatchers.Folder("SynthesisCleanFixture"), "SynthesisCleanFixture.csproj", tree.Path("builds"), cancel: TestContext.Current.CancellationToken);

        PatcherScan.WritesToDisk(built, PatcherAssembly.IsHost).ShouldBeFalse();
        File.ReadAllText(Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(built))!, "writes-to-disk")).ShouldStartWith("false\n");
        PatcherScan.Writes(typeof(SynthesisRunTests).Assembly.Location).ShouldBeTrue();
    }

    [Fact]
    public void TheRegistryListsEachVisiblePatcherWithItsRepositoryProjectNameGamesAndCommit()
    {
        const string Listing = """
            { "Repositories": [
              { "User": "someone", "Repository": "Patchers", "Sha": "abc",
                "Patchers": [
                  { "ProjectPath": "Glow/Glow.csproj", "IncludedLibraries": ["Skyrim"],
                    "Customization": { "Nickname": "Remove Glow", "Visibility": "Visible", "OneLineDescription": "No glow" } },
                  { "ProjectPath": "Old/Old.csproj", "IncludedLibraries": ["Skyrim"], "Customization": { "Visibility": "Exclude" } },
                  { "ProjectPath": "Plain\\Plain.csproj", "IncludedLibraries": ["Fallout4"] } ] } ] }
            """;

        SynthesisRegistry.Read(Listing).ShouldBe(
        [
            new RegistryPatcher("https://github.com/someone/Patchers.git", "Plain\\Plain.csproj", "Plain", "", ["Fallout4"], "abc"),
            new RegistryPatcher("https://github.com/someone/Patchers.git", "Glow/Glow.csproj", "Remove Glow", "No glow", ["Skyrim"], "abc"),
        ], new RegistryComparer());
    }

    private sealed class RegistryComparer : IEqualityComparer<RegistryPatcher>
    {
        public bool Equals(RegistryPatcher? x, RegistryPatcher? y) =>
            x is not null && y is not null && x with { Games = [] } == y with { Games = [] } && x.Games.SequenceEqual(y.Games);

        public int GetHashCode(RegistryPatcher obj) => obj.Project.GetHashCode(StringComparison.Ordinal);
    }

    private static void CopyFolder(string from, string to)
    {
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories).Where(f => !f.Contains("/bin/", StringComparison.Ordinal) && !f.Contains("/obj/", StringComparison.Ordinal)))
        {
            var target = Path.Combine(to, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }
}
