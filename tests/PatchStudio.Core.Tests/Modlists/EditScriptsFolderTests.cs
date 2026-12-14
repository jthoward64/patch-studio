// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists;

public sealed class EditScriptsFolderTests
{
    [Fact]
    public void AnAmethystProfileReadsTheGamesOwnXEditsEditScriptsInAnyCase()
    {
        using var tree = new TempTree();
        tree.File($"{TestAmethyst.Skyrim}/Applications/SSEEdit 4.0.4/Edit Scripts/Old/Plugins/Old.ini", "old");
        tree.File($"{TestAmethyst.Skyrim}/Applications/SSEEdit/Edit Scripts/M8r Complex Item Sorter/Plugins/AWKCR Workbenches.ini", "[Plugin]");
        tree.Dir($"{TestAmethyst.Skyrim}/Applications/Other");

        var source = TestAmethyst.Profile(tree, "");
        var folder = new EditScriptsFolder(source.EditScripts.ShouldNotBeNull());

        source.EditScripts.ShouldBe(tree.Path($"{TestAmethyst.Skyrim}/Applications/SSEEdit/Edit Scripts"));
        folder.Under(@"m8r complex item sorter\plugins").ShouldBe(["M8r Complex Item Sorter/Plugins/AWKCR Workbenches.ini"]);
        using var read = new StreamReader(folder.Open("M8R COMPLEX ITEM SORTER/PLUGINS/awkcr workbenches.ini").ShouldNotBeNull());
        read.ReadToEnd().ShouldBe("[Plugin]");
        folder.Open("../outside.txt").ShouldBeNull();
    }

    [Fact]
    public void AnotherXEditIsTakenWhenTheGamesOwnIsMissingAndNoneWithoutApplications()
    {
        using var tree = new TempTree();
        tree.File("Staging/Applications/xEdit/Edit Scripts/a.txt", "a");
        tree.File("Staging/Applications/Zed/Edit Scripts/b.txt", "b");

        EditScriptsFolder.InAmethyst(tree.Path("Staging"), GameRelease.Fallout4).ShouldBe(tree.Path("Staging/Applications/xEdit/Edit Scripts"));
        EditScriptsFolder.InAmethyst(tree.Path("None"), GameRelease.Fallout4).ShouldBeNull();
    }

    [Fact]
    public void NamesDifferingOnlyInCaseAreReadAsOneFile()
    {
        using var tree = new TempTree();
        tree.File("Edit Scripts/Rules (User)/Foo.ini", "a");
        tree.File("Edit Scripts/Rules (User)/foo.ini", "b");

        new EditScriptsFolder(tree.Path("Edit Scripts")).Under("rules (user)").ShouldHaveSingleItem();
    }
}
