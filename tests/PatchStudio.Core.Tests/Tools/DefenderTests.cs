// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Tools;

public sealed class DefenderTests
{
    [Fact]
    public void AScriptGoesToPowerShellWholeAsOneEncodedArgumentWithNoProfileOrPrompt()
    {
        var arguments = Defender.Arguments(Defender.ScansScript);

        arguments.Take(3).ShouldBe(["-NoProfile", "-NonInteractive", "-EncodedCommand"]);
        arguments.Count.ShouldBe(4);
        arguments[3].ShouldNotContain(" ");
        Encoding.Unicode.GetString(Convert.FromBase64String(arguments[3])).ShouldBe(Defender.ScansScript);
    }

    [Fact]
    public void TheHelperIsExcludedByItsPathAsOneQuotedStringEvenWithAnApostropheInIt()
    {
        var script = Defender.ExcludeScript(@"C:\Users\O'Brien\PatchStudio\PatchStudio.VirtualFolder.Helper.exe");

        script.ShouldStartWith(@"$p = 'C:\Users\O''Brien\PatchStudio\PatchStudio.VirtualFolder.Helper.exe'; ");
        script.ShouldContain("Add-MpPreference -ExclusionProcess $p;");
        script.ShouldContain("(Get-MpPreference).ExclusionProcess -contains $p");
    }

    [Fact]
    public void OffWindowsThereIsNoDefenderToScan()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Defender may scan on Windows");

        Defender.Scans().ShouldBeFalse();
    }
}
