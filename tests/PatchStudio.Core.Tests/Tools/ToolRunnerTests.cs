// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Tools;

/// <summary>Any tool, here a shell script, run on a project: what it is handed, and what becomes of what it makes.</summary>
public sealed class ToolRunnerTests
{
    private const string Mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";

    [Fact]
    public void AToolsFilesRecordsAndStateGoIntoALayerAndItsNextRunFindsItsStateAgainAfterASave()
    {
        using var tree = new TempTree();
        var (session, boots) = Open(tree);
        var runner = new ToolRunner(session, tree.Path("cache"));
        var tool = new ShellTool(
            """
            cat textures/a.dds > textures/made.dds
            echo changed > textures/a.dds
            rm textures/b.dds
            echo loser > both.txt
            echo winner > "$OUT/both.txt"
            echo temporary > "$OWN/log.txt"
            echo run >> "$STATE/cache/runs.txt" 2> /dev/null || { mkdir "$STATE/cache"; echo first > "$STATE/cache/runs.txt"; }
            """,
            records: _ => new ToolRecords([new AddRule(new Edit(boots, new SetName("Tool Boots")))], []));

        var output = runner.Run(tool, cancel: TestContext.Current.CancellationToken);

        output.Files.Texts().ShouldBe(new Dictionary<string, string> { ["textures/made.dds"] = "a", ["textures/a.dds"] = "changed\n", ["both.txt"] = "winner\n" }, ignoreOrder: true);
        output.State.Texts().ShouldBe(new Dictionary<string, string> { ["cache/runs.txt"] = "first\n" });
        output.Deleted.ShouldBe(["textures/b.dds"]);
        (File.ReadAllText(tree.Path($"{Mods}/Base/textures/a.dds")), File.ReadAllText(tree.Path($"{Mods}/Base/textures/b.dds"))).ShouldBe(("a", "b"));
        Directory.EnumerateFileSystemEntries(tree.Path("cache/runs")).ShouldBeEmpty();
        session.Project.Layers.ShouldAllBe(l => l.Run == null);
        using (output.Step().Hold())
        {
            session.Generate("t", output.Step());
        }
        (session.Project.Layers.Single(l => l.Id == "t").Run!.Generator, session.Project.Layers.Single(l => l.Id == "t").Run!.Version).ShouldBe((ToolGenerator.Of(ToolKind.Custom), "1"));
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out").Problems.ShouldBeEmpty();
        File.Exists(tree.Path("out/textures/made.dds")).ShouldBeTrue();
        File.Exists(tree.Path("out/cache/runs.txt")).ShouldBeFalse();
        using (var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE))
        {
            written.Armors.Single().Name!.String.ShouldBe("Tool Boots");
        }

        ProjectFolder.Save(session.Folder, session.Project);
        ProjectFolder.Load(session.Folder).Unwrap().Project.Layers.Single(l => l.Id == "t").State.Texts()["cache/runs.txt"].ShouldBe("first\n");
        var again = runner.Run(tool, "t", cancel: TestContext.Current.CancellationToken);
        using (again.Step().Hold())
        {
            session.Rerun("t", again.Step());
        }
        session.Project.Layers.Single(l => l.Id == "t").State.Texts()["cache/runs.txt"].ShouldBe("first\nrun\n");
        session.Undo();
        session.Project.Layers.Single(l => l.Id == "t").State.Texts()["cache/runs.txt"].ShouldBe("first\n");
        ProjectArchive.Export(session.Project, tree.Path("p.zip"));
        ProjectArchive.Import(tree.Path("p.zip"), tree.Path("unpacked")).Unwrap().Project.Layers.Single(l => l.Id == "t").State.Texts()["cache/runs.txt"].ShouldBe("first\n");
    }

    [Fact]
    public void AToolThatAsksForNoModlistRunsWithoutAMountAndWhatItPrintsIsGivenWhenItFails()
    {
        using var tree = new TempTree();
        var (session, _) = Open(tree);
        var runner = new ToolRunner(session, tree.Path("cache"));

        runner.Run(new ShellTool("ls -A | wc -l | tr -d ' ' > \"$OUT/seen.txt\"", shown: ModlistShown.None), cancel: TestContext.Current.CancellationToken)
            .Files.Texts().ShouldBe(new Dictionary<string, string> { ["seen.txt"] = "0\n" });
        var failed = Should.Throw<ToolFailedException>(() =>
            runner.Run(new ShellTool("echo half > \"$OUT/half.txt\"; echo 'error: no disc' >&2; exit 3", shown: ModlistShown.None), cancel: TestContext.Current.CancellationToken));

        failed.Message.ShouldContain("3");
        failed.Output.ShouldBe("error: no disc");
        Directory.EnumerateFileSystemEntries(tree.Path("cache/runs")).ShouldBeEmpty();
        // only the first run's file is left, which nothing has taken yet
        Directory.GetDirectories(session.LayerRoot).ShouldHaveSingleItem();
    }

    [Fact]
    public void StoppingAToolStopsTheProgramsItStartedAndKeepsNothing()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Git's sh starts a program in the background outside the Windows process tree, where stopping the tool cannot reach it");
        using var tree = new TempTree();
        var (session, _) = Open(tree);
        using var cancel = new CancellationTokenSource();
        var started = tree.Path("started");
        var run = Task.Run(
            () => new ToolRunner(session, tree.Path("cache")).Run(new ShellTool($"echo half > half.txt; sleep 600 & echo $! > '{started}.part'; mv '{started}.part' '{started}'; wait"), cancel: cancel.Token),
            TestContext.Current.CancellationToken);
        SpinWait.SpinUntil(() => File.Exists(started), TimeSpan.FromSeconds(30)).ShouldBeTrue();
        var child = int.Parse(File.ReadAllText(started), System.Globalization.CultureInfo.InvariantCulture);

        cancel.Cancel();

        Should.Throw<OperationCanceledException>(() => run.GetAwaiter().GetResult());
        SpinWait.SpinUntil(() => !Running(child), TimeSpan.FromSeconds(10)).ShouldBeTrue();
        Directory.EnumerateFileSystemEntries(tree.Path("cache/runs")).ShouldBeEmpty();
        Directory.EnumerateFileSystemEntries(session.LayerRoot).ShouldBeEmpty();
    }

    [Fact]
    public void AToolThatLogsAFailureAndWaitsForEverIsStoppedAndNothingOfItIsKept()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Git's sh starts a program in the background outside the Windows process tree, where stopping the tool cannot reach it");
        using var tree = new TempTree();
        var (session, _) = Open(tree);
        var child = tree.Path("child");
        var tool = new ShellTool($"echo half > half.txt; echo printed; sleep 600 & echo $! > '{child}'; echo 'failed: Boots' > \"$OWN/log.txt\"; wait")
        {
            Then = [$"touch '{tree.Path("second")}'"],
            Fails = (run, _) => Path.Combine(run.Folder, "log.txt") is var log && File.Exists(log) && File.ReadAllText(log).TrimEnd() is { Length: > 0 } said ? said : null,
        };

        var failed = Should.Throw<ToolFailedException>(() => new ToolRunner(session, tree.Path("cache")).Run(tool, cancel: TestContext.Current.CancellationToken));

        (failed.Message, failed.Output).ShouldBe(("failed: Boots", "printed"));
        var id = int.Parse(File.ReadAllText(child), System.Globalization.CultureInfo.InvariantCulture);
        SpinWait.SpinUntil(() => !Running(id), TimeSpan.FromSeconds(10)).ShouldBeTrue();
        File.Exists(tree.Path("second")).ShouldBeFalse();
        Directory.EnumerateFileSystemEntries(tree.Path("cache/runs")).ShouldBeEmpty();
        Directory.EnumerateFileSystemEntries(session.LayerRoot).ShouldBeEmpty();
    }

    [Fact]
    public void AToolThatEndsWellIsStillFailedByWhatItPrintedByMissingInputsOrByWhatItMade()
    {
        using var tree = new TempTree();
        var (session, _) = Open(tree);
        string Failed(ShellTool tool) =>
            Should.Throw<ToolFailedException>(() => new ToolRunner(session, tree.Path("cache")).Run(tool, cancel: TestContext.Current.CancellationToken)).Message;
        var ran = tree.Path("ran");

        Failed(new ShellTool("echo wrong") { Fails = (_, printed) => printed.Contains("wrong", StringComparison.Ordinal) ? "said so" : null }).ShouldBe("said so");
        Failed(new ShellTool($"touch '{ran}'")
        {
            Inputs = run => _ = File.Exists(Path.Combine(run.Data!, "textures/a.dds")) && !File.Exists(Path.Combine(run.Data!, "preset.xml")) ? throw new ToolFailedException("no preset") : 0,
        }).ShouldBe("no preset");
        File.Exists(ran).ShouldBeFalse();
        Failed(new ShellTool("echo a > a.nif") { Made = run => _ = File.Exists(Path.Combine(run.Data!, "b.nif")) ? 0 : throw new ToolFailedException("no b.nif") }).ShouldBe("no b.nif");
        Directory.EnumerateFileSystemEntries(session.LayerRoot).ShouldBeEmpty();
    }

    [Fact]
    public void SeveralStartsMakeOneResultAndNamesDifferingOnlyInCaseAreOneFileAsLastWritten()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "needs a case-sensitive file system");
        using var tree = new TempTree();
        var (session, _) = Open(tree);
        var tool = new ShellTool("echo 1 > one.txt; echo early > \"$OUT/A.nif\"; touch -d 2020-01-01 \"$OUT/A.nif\"; echo s > \"$STATE/S\"")
        {
            Then = ["cat one.txt > two.txt; echo late > \"$OUT/a.nif\"; echo t > \"$STATE/s\"; touch -d 2020-01-01 \"$STATE/s\""],
        };

        var output = new ToolRunner(session, tree.Path("cache")).Run(tool, cancel: TestContext.Current.CancellationToken);

        output.Files.List.Count.ShouldBe(3);
        (Text(output.Files, "one.txt"), Text(output.Files, "two.txt"), Text(output.Files, "a.nif")).ShouldBe(("1\n", "1\n", "late\n"));
        output.State.Texts().Values.ShouldBe(["s\n"]);

        static string Text(LayerFiles files, string path)
        {
            using var reader = new StreamReader(files.Open(path).Unwrap());
            return reader.ReadToEnd();
        }
    }

    [Fact]
    public void AProgramEndsWhenItDoesThoughOneItLeftRunningCouldStillPrint()
    {
        using var tree = new TempTree();
        var watch = Stopwatch.StartNew();

        var (code, printed) = ToolProcess.Run(new ToolCommand(Sh.Program, ["-c", "sleep 20 & echo done"], tree.Root), cancel: TestContext.Current.CancellationToken);

        (code, printed).ShouldBe((0, "done"));
        watch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(15));
        var missing = Should.Throw<ToolFailedException>(() => ToolProcess.Run(new ToolCommand(tree.Path("missing"), [], tree.Root), cancel: TestContext.Current.CancellationToken));
        missing.Failure.ShouldBe(ToolFailure.DidNotStart);
        missing.Named.ShouldBe(["missing"]);
        missing.Message.ShouldContain(tree.Path("missing"));
    }

    [Fact]
    public void AModsFileChangedPastTheDataFolderIsToldEvenWhenTheToolFails()
    {
        using var tree = new TempTree();
        var (session, _) = Open(tree);
        var real = tree.Path($"{Mods}/Base/textures/a.dds");
        IReadOnlyList<string> changed = [];

        Should.Throw<ToolFailedException>(() => new ToolRunner(session, tree.Path("cache")).Run(
            new ShellTool($"echo longer > '{real}'; exit 1"), changed: c => changed = c, cancel: TestContext.Current.CancellationToken));

        changed.ShouldBe([real]);
    }

    private static bool Running(int id)
    {
        try
        {
            using var process = Process.GetProcessById(id);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static (ProjectSession Session, FormKey Boots) Open(TempTree tree)
    {
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var boots = master.Armors.AddNew("Boots");
        boots.Name = "Boots";
        tree.Dir($"{Mods}/Base");
        master.WriteToBinary(tree.Path($"{Mods}/Base/Base.esm"));
        tree.File($"{Mods}/Base/textures/a.dds", "a");
        tree.File($"{Mods}/Base/textures/b.dds", "b");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var project = Project.Of([]);
        ProjectFolder.Create(tree.Path("project"), project);
        return (new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), project, tree.Path("project"), []), boots.FormKey);
    }
}
