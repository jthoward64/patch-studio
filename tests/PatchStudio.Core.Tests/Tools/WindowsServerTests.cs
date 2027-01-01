// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Tools;

/// <summary>A program asked over HTTP, directly and by the script beside it in Wine's Flatpak. The program only waits, and the test answers on its port.</summary>
public sealed class WindowsServerTests : IDisposable
{
    private const string Said = "it’s \"said\" $(here)\nand there";

    private readonly TempTree _tree = new();
    private readonly HttpListener _listener = new();
    private readonly int _port;

    public WindowsServerTests()
    {
        using (var free = new TcpListener(IPAddress.Loopback, 0))
        {
            free.Start();
            _port = ((IPEndPoint)free.LocalEndpoint).Port;
        }
        _listener.Prefixes.Add($"http://127.0.0.1:{_port}/");
    }

    public void Dispose()
    {
        _listener.Close();
        _tree.Dispose();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ItIsWaitedForAndAnswersWhatIsPostedUntilItIsStopped(bool script)
    {
        SkipWinesOnWindows(script);
        using var server = Start(script, () => Task.Delay(700).ContinueWith(_ => Answer(), TaskScheduler.Default));

        server.Post("/say", Said).ShouldBe($"/say {Said}");
        server.Post("/again", "x").ShouldBe("/again x");
        File.ReadAllText(_tree.Path("app/threads")).Trim().ShouldBe("2");
        _listener.Stop();
        server.Post("/gone", "x").ShouldBeNull();
        server.Dispose();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OneThatEndsBeforeItAnswersFailsAndOneThatNeverAnswersIsStopped(bool script)
    {
        SkipWinesOnWindows(script);
        Should.Throw<ToolFailedException>(() => Start(script, () => { }, "exit 3"));

        using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        _ = Should.Throw<OperationCanceledException>(() => Start(script, () => { }, cancel: cancel.Token));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OneThatTakesARequestButNeverAnswersIsStoppedAtOnce(bool script)
    {
        SkipWinesOnWindows(script);
        using var silent = new TcpListener(IPAddress.Loopback, _port);
        using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        var since = Stopwatch.StartNew();

        _ = Should.Throw<OperationCanceledException>(() => Start(script, silent.Start, cancel: cancel.Token));

        since.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void AHostKnowsWhenThePortIsAlreadyListenedOn()
    {
        IWindowsHost host = new ShellHost(_tree.Dir("host"));
        host.Taken(_port).ShouldBeFalse();
        _listener.Start();
        host.Taken(_port).ShouldBeTrue();
        new WineFlatpak(_tree.Dir("wine")).ShouldBeAssignableTo<IWindowsHost>()!.Taken(_port).ShouldBeFalse();
    }

    private static void SkipWinesOnWindows(bool script) => Assert.SkipWhen(script && OperatingSystem.IsWindows(), "Wine's script runs on Linux.");

    private IWindowsServer Start(bool script, Action started, string then = "exec sleep 60", CancellationToken? cancel = null)
    {
        var program = _tree.File("app/server.exe", $"echo $THREADS > threads; {then}");
        var server = new ServerProgram(program, _tree.Dir("app"), _port) { Environment = new Dictionary<string, string> { ["THREADS"] = "2" } };
        started();
        var stop = cancel ?? TestContext.Current.CancellationToken;
        if (!script)
        {
            return ((IWindowsHost)new ShellHost(_tree.Dir("host"))).Serve(server, stop);
        }
        _tree.File("bin/wine", "#!/bin/sh\nexec /bin/sh \"$@\"\n");
        _ = Sh.Runnable(_tree.Path("bin/wine"));
        return ServerScript.Start(
            new ToolCommand("bash", ServerScript.Arguments(server), _tree.Root)
            {
                Environment = new Dictionary<string, string?> { ["THREADS"] = "2", ["PATH"] = $"{_tree.Path("bin")}:{Environment.GetEnvironmentVariable("PATH")}" },
            },
            _tree.Dir("asked in"), stop);
    }

    private void Answer()
    {
        _listener.Start();
        new Thread(() =>
        {
            try
            {
                while (true)
                {
                    var asked = _listener.GetContext();
                    using var reading = new StreamReader(asked.Request.InputStream);
                    asked.Response.OutputStream.Write(System.Text.Encoding.UTF8.GetBytes($"{asked.Request.Url!.AbsolutePath} {reading.ReadToEnd()}"));
                    asked.Response.Close();
                }
            }
            catch (Exception e) when (e is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                // stopped
            }
        })
        { IsBackground = true }.Start();
    }
}
