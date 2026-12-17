// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Tools;

/// <summary>What a run is shown of the project's other layers, its own earlier output and the project's exported mod.</summary>
public sealed class LowerLayersTests
{
    private const string Mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
    // everything in the data folder but the plugin, each file with its text
    private const string ListAll = """find . -type f ! -name '*.esm' ! -name '*.esp' | LC_ALL=C sort | while read -r f; do echo "$f $(cat "$f")"; done > "$OUT/seen.txt" """;

    [Fact]
    public void ARunSeesTheEnabledLayersBelowItOverTheModlistAndNeitherThoseAboveNorItsOwnLastOutput()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the tool is a shell script");
        using var tree = new TempTree();
        var session = Open(tree);
        Take(session, "low", "echo low > a.dds; echo low > b.dds; echo low > low.dds");
        Take(session, "off", "echo off > off.dds; echo off > a.dds");
        session.Edit(p => LayerOperations.SetEnabled(p, "off", false));
        Take(session, "mid", "echo mid > B.DDS; echo mid > mid.dds; echo mid > own.dds");
        Take(session, "run", "echo run > own.dds");
        Take(session, "high", "echo high > a.dds; echo high > high.dds");

        Seen(session, "run").ShouldBe(["./a.dds low", "./b.dds mid", "./low.dds low", "./mid.dds mid", "./own.dds mid", "./plain.dds plain"]);
        Seen(session, "run", ModlistShown.BelowAndOwn).ShouldBe(["./a.dds low", "./b.dds mid", "./low.dds low", "./mid.dds mid", "./own.dds run", "./plain.dds plain"]);
        // a new layer goes above the active one
        Seen(session, null).ShouldContain("./high.dds high");
        Seen(session, "low").ShouldBe(["./a.dds plain", "./plain.dds plain"]);
    }

    [Fact]
    public void FilesOfLayersBelowHaveTheirRecordedTimeHoweverTheProjectWasCopied()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the tool is a shell script");
        using var tree = new TempTree();
        var session = Open(tree);
        Take(session, "low", "echo low > low.dds; touch -d '2020-01-02T03:04:05.123456789Z' low.dds");
        var listed = session.Project.Layers.Single(l => l.Id == "low").Files.List["low.dds"];
        listed.Written.ShouldBe(new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc).AddTicks(1234567));
        ProjectFolder.Save(tree.Path("P"), session.Project);
        var kept = Directory.GetFiles(tree.Path("P/runs"), "low.dds", SearchOption.AllDirectories).Single();
        File.SetLastWriteTimeUtc(kept, DateTime.UtcNow);

        Run(session, "echo run", null, record: run => File.GetLastWriteTimeUtc(Path.Combine(run.Data!, "low.dds")).ShouldBe(listed.Written));
    }

    [Fact]
    public void AToolThatUpdatesItsOutputKeepsWhatItLeavesAndLosesWhatItDeletes()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the tool is a shell script");
        using var tree = new TempTree();
        var session = Open(tree);
        Take(session, "low", "echo low > low.dds");
        Take(session, "run", "echo one > kept.dds; echo one > changed.dds; echo one > gone.dds; echo one > low.dds");
        var before = session.Project.Layers.Single(l => l.Id == "run").Files.List["kept.dds"];

        var output = Run(session, "echo two > changed.dds; echo two > new.dds; rm gone.dds a.dds", "run", ModlistShown.BelowAndOwn);

        output.Files.Texts().ShouldBe(
            new Dictionary<string, string> { ["kept.dds"] = "one\n", ["low.dds"] = "one\n", ["changed.dds"] = "two\n", ["new.dds"] = "two\n" }, ignoreOrder: true);
        output.Files.List["kept.dds"].ShouldBe(before);
        output.Deleted.ShouldBe(["a.dds"]);
        session.Project.Layers.Single(l => l.Id == "run").Files.Texts().Keys.ShouldBe(["kept.dds", "changed.dds", "gone.dds", "low.dds"], ignoreOrder: true);
    }

    [Fact]
    public void SavingTheProjectWhileAToolReadsALayersFilesLeavesThemWhereItReadsThem()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the tool is a shell script");
        using var tree = new TempTree();
        var session = Open(tree);
        Take(session, "low", "echo low > low.dds; echo low > other.dds");

        Run(session, "echo run", null, record: run =>
        {
            ProjectFolder.Save(tree.Path("P"), session.Project);
            (File.ReadAllText(Path.Combine(run.Data!, "low.dds")), File.ReadAllText(Path.Combine(run.Data!, "other.dds"))).ShouldBe(("low\n", "low\n"));
        });

        ProjectFolder.Load(tree.Path("P")).Unwrap().Project.Layers.Single(l => l.Id == "low").Files.Texts()["low.dds"].ShouldBe("low\n");
        session.Project.Layers.Single(l => l.Id == "low").Files.Texts()["low.dds"].ShouldBe("low\n");
        Directory.EnumerateFileSystemEntries(tree.Path("layers")).ShouldBeEmpty();
    }

    [Fact]
    public void ARunDoesNotStartOverAFileOfALayerBelowThatIsGone()
    {
        using var tree = new TempTree();
        var session = Open(tree);
        Generate(session, "low", RunFiles.Made(tree.Path("layers"), ("low.dds", "low"), ("gone.dds", "gone")));
        File.Delete(Directory.GetFiles(tree.Path("layers"), "gone.dds", SearchOption.AllDirectories).Single());

        Should.Throw<ProblemException>(() => Run(session, "echo run", null)).Problem.ShouldBe(new LayerFileGone("gone.dds"));

        Directory.EnumerateFileSystemEntries(tree.Path("cache/runs")).ShouldBeEmpty();
    }

    [Fact]
    public void TheProjectsOwnExportedModIsNotShown()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the tool is a shell script");
        using var tree = new TempTree();
        var session = Open(tree);
        session.Do([new AddRule(new Edit(new FormKey(ModKey.FromFileName("Base.esm"), 0x800), new SetName("Edited")))]);
        Take(session, "run", "echo run > own.dds; echo run > a.dds");
        session.ExportAs(ExportFormat.Plugin, tree.Path($"{Mods}/Out"), "Out").Problems.ShouldBeEmpty();
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Out.esp\n");

        var reopened = ProjectSession.Open(TestAmethyst.Profile(tree, "+Out\n+Base\n"), session.Project, [], options: Options(tree));

        Seen(reopened, "run").ShouldBe(["./a.dds plain", "./plain.dds plain"]);
    }

    private static string[] Seen(ProjectSession session, string? again, ModlistShown shown = ModlistShown.Below)
    {
        var seen = Run(session, ListAll, again, shown).Files.Texts()["seen.txt"];
        return seen.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    private static void Take(ProjectSession session, string id, string script)
    {
        var output = Run(session, script, null);
        Generate(session, id, output.Files);
    }

    private static void Generate(ProjectSession session, string id, LayerFiles files)
    {
        using var held = files.Hold();
        session.Generate(id, RunFiles.Step(files));
    }

    private static ToolOutput Run(ProjectSession session, string script, string? again, ModlistShown shown = ModlistShown.Below, Action<ToolRun>? record = null)
    {
        var tool = new ShellTool(script, shown, run =>
        {
            record?.Invoke(run);
            return ToolRecords.None;
        });
        return new ToolRunner(session, Path.Combine(Path.GetDirectoryName(session.LayerRoot)!, "cache")).Run(tool, again, cancel: TestContext.Current.CancellationToken);
    }

    private static SessionOptions Options(TempTree tree) => SessionOptions.Default with { Layers = tree.Path("layers") };

    private static ProjectSession Open(TempTree tree)
    {
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.Add(new Armor(new FormKey(master.ModKey, 0x800), SkyrimRelease.SkyrimSE) { EditorID = "Boots", Name = "Boots" });
        tree.Dir($"{Mods}/Base");
        master.WriteToBinary(tree.Path($"{Mods}/Base/Base.esm"));
        tree.File($"{Mods}/Base/a.dds", "plain");
        tree.File($"{Mods}/Base/plain.dds", "plain");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        return new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), Project.Of([]), [], options: Options(tree));
    }
}
