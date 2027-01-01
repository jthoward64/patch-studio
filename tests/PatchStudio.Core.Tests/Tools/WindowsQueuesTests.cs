// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Tools;

/// <summary>Programs run in several queues at once, by a host that starts each and by the script Wine's Flatpak runs them all with.</summary>
public sealed class WindowsQueuesTests : IDisposable
{
    // adds its other arguments, each in brackets, to the file named first
    private const string Note = """out="$1"; shift; for a in "$@"; do printf '[%s]' "$a" >> "$out"; done; printf '\n' >> "$out"; : > "here-$(basename "$out")"; """;

    // Git's shell puts file names in the place of a * it is given
    private static readonly string[] Awkward =
        ["", "two words", "\"quoted\" 'too'", "$(echo no) `echo no` $HOME", "a & b | c > d; e", "-dash", "new\nline", "that’s… ok", .. OperatingSystem.IsWindows() ? (string[])[] : ["*"], "end\\"];

    private readonly TempTree _tree = new();

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void AHostRunsEachQueueInOrderWithEveryArgumentAsItWas()
    {
        var program = _tree.File("note.exe", Note);
        IWindowsHost host = new ShellHost(_tree.Dir("host"));
        var ended = new ConcurrentBag<(WindowsRun, int)>();
        var (one, two, failing) = (Queue(program, "one"), Queue(program, "two"), new WindowsRun(_tree.File("fail.exe", "exit 3"), _tree.Root, []));

        host.RunAll([[failing, .. one], two], (run, exit) => ended.Add((run, exit)), TestContext.Current.CancellationToken);

        ended.ShouldBe([(failing, 3), .. one.Concat(two).Select(r => (r, 0))], ignoreOrder: true);
        Check("one", "two");
    }

    [Fact]
    public void WinesScriptRunsEachQueueInOrderWithEveryArgumentAsItWas()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Wine's script runs on Linux.");
        }
        _tree.File("bin/wineserver", "#!/bin/sh\n");
        // reads its input, as a program that would eat the rest of its queue does
        _tree.File("bin/wine", "#!/bin/sh\ncat > /dev/null; shift; " + Note + "[ \"$1\" != last ] || exit 5\n");
        foreach (var name in (string[])["wine", "wineserver"])
        {
            _ = Sh.Runnable(_tree.Path($"bin/{name}"));
        }
        string[] queues = [_tree.File("q/0", WineFlatpak.QueueOf(Queue("note.exe", "one"))), _tree.File("q/1", WineFlatpak.QueueOf(Queue("note.exe", "two")))];

        var (exit, printed) = ToolProcess.Run(new ToolCommand("bash", ["-c", WineFlatpak.Queues, "bash", .. queues], _tree.Dir("q"))
        {
            Environment = new Dictionary<string, string?> { ["PATH"] = $"{_tree.Path("bin")}:{Environment.GetEnvironmentVariable("PATH")}" },
        }, cancel: TestContext.Current.CancellationToken);

        exit.ShouldBe(0);
        printed.Split('\n').ShouldBe(["0 0 0", "0 1 0", "0 2 5", "1 0 0", "1 1 0", "1 2 5"], ignoreOrder: true);
        Check("one", "two");
    }

    [Fact]
    public void WhenWineEndsBeforeEveryProgramRanThatIsToldAndNotTakenForDone()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Wine runs on Linux.");
        }
        _tree.Dir("installed/app/org.winehq.Wine/x86_64/stable/active");
        IWindowsHost host = new WineFlatpak(_tree.Dir("wine"), Sh.Runnable(_tree.File("flatpak", "#!/bin/sh\necho 0 0 0; echo killed >&2; exit 137\n")), _tree.Path("installed"));
        var ended = new ConcurrentBag<(WindowsRun, int)>();
        var queue = Queue("note.exe", "one");

        var failed = Should.Throw<ToolFailedException>(() => host.RunAll([queue], (run, exit) => ended.Add((run, exit)), TestContext.Current.CancellationToken));

        failed.Output.ShouldBe("killed");
        ended.ShouldBe([(queue[0], 0)]);
        Directory.EnumerateFileSystemEntries(_tree.Path("wine/queues")).ShouldBeEmpty();
    }

    [Fact]
    public void CancellingStopsEveryQueue()
    {
        var program = _tree.File("wait.exe", "echo started >> \"$1\"; sleep 30");
        IWindowsHost host = new ShellHost(_tree.Dir("host"));
        using var cancel = new CancellationTokenSource();
        var marks = _tree.Path("marks");
        List<WindowsRun> queue = [new(program, _tree.Root, [marks]), new(program, _tree.Root, [marks])];
        var running = Task.Run(() => host.RunAll([queue, queue], (_, _) => { }, cancel.Token), TestContext.Current.CancellationToken);
        SpinWait.SpinUntil(() => File.Exists(marks) && Marks(marks) == 2, TimeSpan.FromSeconds(20)).ShouldBeTrue();

        cancel.Cancel();

        _ = Should.Throw<OperationCanceledException>(() => running.WaitAsync(TimeSpan.FromSeconds(10), CancellationToken.None).GetAwaiter().GetResult());
        Marks(marks).ShouldBe(2);
    }

    // the scripts may still have it open to write
    private static int Marks(string path)
    {
        using var reader = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
        return reader.ReadToEnd().Count(c => c == '\n');
    }

    private List<WindowsRun> Queue(string program, string name) =>
        [new(program, In(name), [_tree.Path(name), "first"]), new(program, In(name), [_tree.Path(name), .. Awkward]), new(program, In(name), [_tree.Path(name), "last"])];

    private string In(string name) => _tree.Dir($"in {name}");

    private void Check(params string[] names)
    {
        foreach (var name in names)
        {
            File.ReadAllText(_tree.Path(name)).ShouldBe($"[first]\n{string.Concat(Awkward.Select(a => $"[{a}]"))}\n[last]\n");
            Directory.GetFiles(In(name)).ShouldBe([Path.Combine(In(name), $"here-{name}")]);
        }
    }
}
