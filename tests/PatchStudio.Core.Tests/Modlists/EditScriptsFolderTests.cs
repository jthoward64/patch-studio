// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.ModManagers.Mo2;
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
    public void AnMo2InstanceReadsTheEditScriptsBesideTheGamesOwnXEditAmongItsExecutables()
    {
        using var tree = new TempTree();
        tree.File("tools/xEdit/Edit Scripts/a.txt", "a");
        tree.File("tools/SSEEdit/Edit Scripts/M8r Complex Item Sorter/Plugins/AWKCR Workbenches.ini", "[Plugin]");
        tree.Dir("tools/LOOT");
        string Windows(string path) => (OperatingSystem.IsWindows() ? "" : "Z:") + tree.Path(path).Replace('\\', '/');
        var ini = TestMo2.Instance(tree, "", $"""
            [customExecutables]
            1\title=LOOT
            1\binary={Windows("tools/LOOT/LOOT.exe")}
            2\title=xEdit
            2\binary={Windows("tools/xEdit/xEdit64.exe")}
            3\title=SSEEdit
            3\binary={Windows("tools/SSEEdit/SSEEdit.exe")}
            size=3
            """);
        tree.File("MO2/profiles/P/plugins.txt", "");

        var source = Mo2Source.FromInstance(ini, "P");

        source.EditScripts.ShouldBe(tree.Path("tools/SSEEdit/Edit Scripts"));
        new EditScriptsFolder(source.EditScripts!).Under("M8r Complex Item Sorter/Plugins").ShouldHaveSingleItem();
        Mo2Source.FromInstance(TestMo2.Instance(tree, "", directory: "Bare"), "P").EditScripts.ShouldBeNull();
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
