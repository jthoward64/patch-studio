// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Sources;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Discovery;

public sealed class Mo2DiscoveryTests
{
    [Fact]
    public void FindsGlobalInstancesAndSkipsBrokenOnes()
    {
        using var tree = new TempTree();
        var ini = TestMo2.Instance(tree, "", directory: "Local/ModOrganizer/Skyrim");
        tree.File("Local/ModOrganizer/Broken/ModOrganizer.ini", "[General]\ngameName=Morrowind\n");
        tree.Dir("Local/ModOrganizer/NoIni");

        var found = Mo2Discovery.Find([tree.Path("Local"), tree.Path("Nowhere")]).ShouldHaveSingleItem();

        found.Name.ShouldBe("Skyrim / P");
        found.Source.ShouldBe(new Mo2Profile(ini, "P"));
    }
}
