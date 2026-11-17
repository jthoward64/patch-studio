// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.GameSetup.Games;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup.Games;

public sealed class BethesdaIniTests
{
    [Fact]
    public void LaterFileOverridesAndMissingFilesAreSkipped()
    {
        using var tree = new TempTree();
        var low = tree.File("low.ini", "; comment\n[Archive]\nsResourceArchiveList=a.bsa\nOther=1\n");
        var high = tree.File("high.ini", "[ARCHIVE]\nSRESOURCEARCHIVELIST=b.bsa, c.bsa\n");

        var ini = BethesdaIni.Load([low, tree.Path("missing.ini"), high]);

        ini.GetList("Archive/sResourceArchiveList").ShouldBe(["b.bsa", "c.bsa"]);
        ini.Get("archive/other").ShouldBe("1");
    }
}
