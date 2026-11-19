// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Shouldly;

namespace PatchStudio.Tests;

public sealed class DesktopEntryTests
{
    private static readonly string Flatpak = Path.Combine(AppContext.BaseDirectory, "flatpak");

    private static string FlatpakFile(string extension) => Path.Combine(Flatpak, DesktopEntry.Id + extension);

    [Fact]
    public void TheFlatpakIsBuiltUnderTheAppId() =>
        File.ReadAllLines(FlatpakFile(".yml")).ShouldContain($"app-id: {DesktopEntry.Id}");

    [Fact]
    public void TheDesktopEntryShowsTheIconAndRunsTheFlatpaksCommand()
    {
        var lines = File.ReadAllLines(FlatpakFile(".desktop"));
        lines.ShouldContain($"Icon={DesktopEntry.Id}");
        lines.ShouldContain("Exec=patchstudio");
        File.ReadAllLines(FlatpakFile(".yml")).ShouldContain("command: patchstudio");
        File.Exists(FlatpakFile(".svg")).ShouldBeTrue();
    }

    [Fact]
    public void TheMetainfoDescribesTheAppAndLaunchesItsDesktopEntry()
    {
        var component = XDocument.Load(FlatpakFile(".metainfo.xml")).Root!;
        component.Element("id")!.Value.ShouldBe(DesktopEntry.Id);
        component.Element("launchable")!.Value.ShouldBe(DesktopEntry.Id + ".desktop");
    }

    [Fact]
    public void WindowsReportTheAppIdOnWaylandAndX11()
    {
        Program.WaylandOptions().AppId.ShouldBe(DesktopEntry.Id);
        Program.X11Options().WmClass.ShouldBe(DesktopEntry.Id);
    }
}
