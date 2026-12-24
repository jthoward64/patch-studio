// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Tools;

/// <summary>Setting Wine up, with scripts in the place of Flatpak and Wine.</summary>
public sealed class WineFlatpakTests : IDisposable
{
    private readonly TempTree _tree = new();

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void ASetupThatFailedPartWayIsMadeAgainAndAWholeOneIsKept()
    {
        var host = Host();
        _tree.File("fails", "wineboot");

        Should.Throw<ToolFailedException>(() => Prepare(host, ProgramWindows.Undrawn)).Output.ShouldContain("no wineboot");
        _tree.File("fails", "reg");
        Should.Throw<ToolFailedException>(() => Prepare(host, ProgramWindows.Undrawn));
        File.Delete(_tree.Path("fails"));
        Asked();

        Prepare(host, ProgramWindows.Undrawn);
        Asked().ShouldBe(["wineboot -i", "reg add"]);
        Prepare(host, ProgramWindows.Undrawn);
        Asked().ShouldBeEmpty();
        host.Documents.ShouldBe(_tree.Path("wine/wine/drive_c/users/me/Documents"));
    }

    [Fact]
    public void WhetherWindowsAreDrawnIsToldAgainUntilItWasTaken()
    {
        var host = Host();
        Prepare(host, ProgramWindows.Undrawn);
        Asked();
        _tree.File("fails", "reg");
        Should.Throw<ToolFailedException>(() => Prepare(host, ProgramWindows.Drawn));
        File.Delete(_tree.Path("fails"));
        Asked();

        Prepare(host, ProgramWindows.Undrawn);

        Asked().ShouldBe(["reg add"]);
        Prepare(host, ProgramWindows.Drawn);
        Asked().ShouldBe(["reg add", "reg delete"]);
    }

    [Fact]
    public void ProgramsThatCannotBeToldWhereTheGameIsDoNotRunWithoutIt()
    {
        var host = Host();
        Prepare(host, ProgramWindows.Drawn);
        host.TellGame("Skyrim Special Edition", @"Z:\game", TestContext.Current.CancellationToken);
        _tree.File("fails", "reg");

        Should.Throw<ToolFailedException>(() => host.TellGame("Skyrim Special Edition", @"Z:\game", TestContext.Current.CancellationToken));
    }

    private static void Prepare(WineFlatpak host, ProgramWindows windows) => host.Prepare(windows, cancel: TestContext.Current.CancellationToken);

    // what Wine was asked since the last look
    private string[] Asked()
    {
        var asked = File.Exists(_tree.Path("asked")) ? _tree.Lines("asked") : [];
        File.Delete(_tree.Path("asked"));
        return asked;
    }

    private WineFlatpak Host()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Wine runs on Linux.");
        }
        _tree.Dir("installed/app/org.winehq.Wine/x86_64/stable/active");
        _ = Sh.Runnable(_tree.File("bin/wineserver", "#!/bin/sh\n"));
        _ = Sh.Runnable(_tree.File("bin/wine", $"#!/bin/sh\ntree='{_tree.Root}'\n" + """
            case $1 in reg) echo "reg $2";; *) echo "$*";; esac >> "$tree/asked"
            [ "$1" != wineboot ] || mkdir -p "$WINEPREFIX/drive_c/users/me" "$WINEPREFIX/drive_c/users/Public"
            [ "$(cat "$tree/fails" 2> /dev/null)" != "$1" ] || { echo "no $1"; exit 1; }
            """));
        var flatpak = Sh.Runnable(_tree.File("flatpak", $"#!/bin/sh\nPATH='{_tree.Path("bin")}':$PATH\n" + """
            while [ "$1" != org.winehq.Wine ]; do
              case $1 in --command=*) program=${1#*=};; --env=*) export "${1#*=}";; esac
              shift
            done
            shift
            exec "$program" "$@"
            """));
        return new(_tree.Dir("wine"), flatpak, _tree.Path("installed"));
    }
}
