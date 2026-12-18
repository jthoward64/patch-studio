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

    public void Dispose() => _tree.Dispose();
}
