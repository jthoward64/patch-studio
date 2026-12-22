// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Tools;

/// <summary>Programs run in several queues at once, by a host that starts each and by the script Wine's Flatpak runs them all with.</summary>
public sealed class WindowsQueuesTests : IDisposable
{
    // adds its other arguments, each in brackets, to the file named first
    private const string Note = """out="$1"; shift; for a in "$@"; do printf '[%s]' "$a" >> "$out"; done; printf '\n' >> "$out"; """;

    private static readonly string[] Awkward = ["", "two words", "\"quoted\" 'too'", "$(echo no) `echo no` $HOME", "a & b | c > d; e", "-dash", "new\nline", "that’s… ok", "*", "end\\"];

    private readonly TempTree _tree = new();

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void AHostRunsEachQueueInOrderWithEveryArgumentAsItWas()
    {
        var program = _tree.File("note.exe", Note);
        IWindowsHost host = new ShellHost(_tree.Dir("host"));
        var ended = 0;

        host.RunAll([Queue(program, "one"), Queue(program, "two")], () => Interlocked.Increment(ref ended), TestContext.Current.CancellationToken);

        ended.ShouldBe(6);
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
        _tree.File("bin/wine", "#!/bin/sh\ncat > /dev/null; shift; " + Note);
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
        printed.Split('\n').ShouldBe(Enumerable.Repeat("ended", 6));
        Check("one", "two");
    }

    [Fact]
    public void CancellingStopsEveryQueue()
    {
        var program = _tree.File("wait.exe", "echo started >> \"$1\"; sleep 30");
        IWindowsHost host = new ShellHost(_tree.Dir("host"));
        using var cancel = new CancellationTokenSource();
        var marks = _tree.Path("marks");
        List<WindowsRun> queue = [new(program, [marks]), new(program, [marks])];
        var running = Task.Run(() => host.RunAll([queue, queue], () => { }, cancel.Token), TestContext.Current.CancellationToken);
        SpinWait.SpinUntil(() => File.Exists(marks) && File.ReadAllLines(marks).Length == 2, TimeSpan.FromSeconds(20)).ShouldBeTrue();

        cancel.Cancel();

        _ = Should.Throw<OperationCanceledException>(() => running.WaitAsync(TimeSpan.FromSeconds(10), CancellationToken.None).GetAwaiter().GetResult());
        File.ReadAllLines(marks).Length.ShouldBe(2);
    }

    private List<WindowsRun> Queue(string program, string name) =>
        [new(program, [_tree.Path(name), "first"]), new(program, [_tree.Path(name), .. Awkward]), new(program, [_tree.Path(name), "last"])];

    private void Check(params string[] names)
    {
        foreach (var name in names)
        {
            File.ReadAllText(_tree.Path(name)).ShouldBe($"[first]\n{string.Concat(Awkward.Select(a => $"[{a}]"))}\n[last]\n");
        }
    }
}
