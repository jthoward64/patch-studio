// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Tools;

public sealed class NativeWindowsTests : IDisposable
{
    private readonly TempTree _tree = new();

    [Theory]
    [InlineData(null, @"C:\given\Documents")]
    [InlineData(@"%USERPROFILE%\Documents", @"C:\given\Documents")]
    [InlineData(@"%userprofile%\OneDrive\Documents", @"C:\given\OneDrive\Documents")]
    [InlineData(@"D:\Documents", null)]
    [InlineData(@"\\server\share\Documents", null)]
    public void AKnownFolderFollowsTheUserFolderOnlyFromInsideIt(string? named, string? lands) =>
        KnownFolders.Following(named, @"C:\given", "Documents").ShouldBe(lands);

    [Fact]
    public void AProgramFindsItsDocumentsAndAppDataInTheFolderItIsGiven()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "runs Windows programs as they are");
        var host = WindowsHosts.For(_tree.Dir("host"));
        host.Prepare(ProgramWindows.Drawn, cancel: TestContext.Current.CancellationToken);

        var (exit, printed) = ToolProcess.Run(host.Command("powershell.exe",
            ["-NoProfile", "-Command", "[Environment]::GetFolderPath('MyDocuments'); [Environment]::GetFolderPath('LocalApplicationData'); [Environment]::GetFolderPath('ApplicationData')"]), cancel: TestContext.Current.CancellationToken);

        exit.ShouldBe(0);
        printed.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .ShouldBe([host.Documents, host.LocalAppData, Path.Combine(_tree.Path("host"), "user", "AppData", "Roaming")]);
        host.Documents.ShouldStartWith(_tree.Path("host"));
    }

    [Theory]
    [InlineData(ProgramWindows.Undrawn, true)]
    [InlineData(ProgramWindows.Drawn, false)]
    public void AProgramWhoseWindowsAreNotDrawnRunsOnADesktopNobodySees(ProgramWindows windows, bool hidden)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "runs Windows programs as they are");
        var host = WindowsHosts.For(_tree.Dir("host"));
        host.Prepare(windows, cancel: TestContext.Current.CancellationToken);

        var (exit, printed) = ToolProcess.Run(host.Command("powershell.exe", ["-NoProfile", "-Command", DesktopName + "; exit 3"]), cancel: TestContext.Current.CancellationToken);

        exit.ShouldBe(3);
        printed.Trim().StartsWith("PatchStudio-", StringComparison.Ordinal).ShouldBe(hidden, printed);
    }

    [Fact]
    public void AWindowOnTheHiddenDesktopIsSeenAndPressed()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows() && Environment.UserInteractive, "shows windows, which a service's session such as ssh's does not");
        var folder = _tree.Dir("host");
        var host = WindowsHosts.For(folder);
        host.Prepare(ProgramWindows.Undrawn, cancel: TestContext.Current.CancellationToken);
        var pressed = Path.Combine(folder, "pressed.txt");
        List<string> seen = [];
        // a window never found leaves the program waiting
        using var patience = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        patience.CancelAfter(TimeSpan.FromMinutes(1));

        WindowedProgram.Run(
            host, folder, Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
            ["-NoProfile", "-Command", "Add-Type -Namespace W -Name M -MemberDefinition '[DllImport(\"user32.dll\", CharSet = CharSet.Unicode)] public static extern int MessageBoxW(IntPtr o, string t, string c, uint k);'; "
            + $"if ([W.M]::MessageBoxW(0, 'Go on?', 'Stand-in', 1) -eq 2) {{ Set-Content '{pressed}' cancelled }}"],
            shown =>
            {
                seen.AddRange(shown.Select(w => w.Itself.Text));
                return shown.Select(w => w.Button("Cancel")).FirstOrDefault(b => b is not null) is { } cancel ? ToolAction.Press(cancel) : null;
            },
            cancel: patience.Token);

        seen.ShouldContain("Stand-in");
        File.ReadAllText(pressed).Trim().ShouldBe("cancelled");
    }

    // the name of the desktop it runs on
    private const string DesktopName = "Add-Type -Namespace W -Name D -MemberDefinition '[DllImport(\"user32.dll\")] public static extern IntPtr GetThreadDesktop(uint t); "
        + "[DllImport(\"kernel32.dll\")] public static extern uint GetCurrentThreadId(); "
        + "[DllImport(\"user32.dll\", CharSet = CharSet.Unicode)] public static extern bool GetUserObjectInformationW(IntPtr o, int i, System.Text.StringBuilder s, int n, out int need);'; "
        + "$s = New-Object Text.StringBuilder 256; $n = 0; [void][W.D]::GetUserObjectInformationW([W.D]::GetThreadDesktop([W.D]::GetCurrentThreadId()), 2, $s, 512, [ref]$n); $s.ToString()";

    public void Dispose() => _tree.Dispose();
}
