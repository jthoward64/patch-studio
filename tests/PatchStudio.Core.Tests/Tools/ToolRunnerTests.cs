// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Mutagen.Bethesda;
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

/// <summary>Any tool, here a shell script, run on a project: what it is handed, and what becomes of what it makes.</summary>
public sealed class ToolRunnerTests
{
    private const string Mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";

    [Fact]
    public void AToolsFilesRecordsAndStateGoIntoALayerAndItsNextRunFindsItsStateAgainAfterASave()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the tool is a shell script");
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
        (session.Project.Layers.Single(l => l.Id == "t").Run!.Generator, session.Project.Layers.Single(l => l.Id == "t").Run!.Version).ShouldBe(("tool:shell", "1"));
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out").Problems.ShouldBeEmpty();
        File.Exists(tree.Path("out/textures/made.dds")).ShouldBeTrue();
        File.Exists(tree.Path("out/cache/runs.txt")).ShouldBeFalse();
        using (var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE))
        {
            written.Armors.Single().Name!.String.ShouldBe("Tool Boots");
        }

        ProjectFolder.Save(tree.Path("P"), session.Project);
        session.Folder = tree.Path("P");
        ProjectFolder.Load(tree.Path("P")).Unwrap().Project.Layers.Single(l => l.Id == "t").State.Texts()["cache/runs.txt"].ShouldBe("first\n");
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
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the tool is a shell script");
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
        Directory.GetDirectories(tree.Path("layers")).ShouldHaveSingleItem();
    }

    [Fact]
    public void StoppingAToolStopsTheProgramsItStartedAndKeepsNothing()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the tool is a shell script");
        using var tree = new TempTree();
        var (session, _) = Open(tree);
        using var cancel = new CancellationTokenSource();
        var started = tree.Path("started");
        var run = Task.Run(
            () => new ToolRunner(session, tree.Path("cache")).Run(new ShellTool($"echo half > half.txt; sleep 600 & echo $! > {started}.part; mv {started}.part {started}; wait"), cancel: cancel.Token),
            TestContext.Current.CancellationToken);
        SpinWait.SpinUntil(() => File.Exists(started), TimeSpan.FromSeconds(30)).ShouldBeTrue();
        var child = int.Parse(File.ReadAllText(started), System.Globalization.CultureInfo.InvariantCulture);

        cancel.Cancel();

        Should.Throw<OperationCanceledException>(() => run.GetAwaiter().GetResult());
        SpinWait.SpinUntil(() => !Running(child), TimeSpan.FromSeconds(10)).ShouldBeTrue();
        Directory.EnumerateFileSystemEntries(tree.Path("cache/runs")).ShouldBeEmpty();
        Directory.EnumerateFileSystemEntries(tree.Path("layers")).ShouldBeEmpty();
    }

    [Fact]
    public void AProgramEndsWhenItDoesThoughOneItLeftRunningCouldStillPrint()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the tool is a shell script");
        using var tree = new TempTree();
        var watch = Stopwatch.StartNew();

        var (code, printed) = ToolProcess.Run(new ToolCommand("/bin/sh", ["-c", "sleep 20 & echo done"], tree.Root), TestContext.Current.CancellationToken);

        (code, printed).ShouldBe((0, "done"));
        watch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(15));
        Should.Throw<ToolFailedException>(() => ToolProcess.Run(new ToolCommand(tree.Path("missing"), [], tree.Root), TestContext.Current.CancellationToken));
    }

    [Fact]
    public void AModsFileChangedPastTheDataFolderIsToldEvenWhenTheToolFails()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the tool is a shell script");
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
        return (new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), Project.Of([]), [], options: SessionOptions.Default with { Layers = tree.Path("layers") }), boots.FormKey);
    }
}
