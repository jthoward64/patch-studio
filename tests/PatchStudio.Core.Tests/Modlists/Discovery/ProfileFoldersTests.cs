// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Discovery;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Discovery;

public sealed class ProfileFoldersTests
{
    [Fact]
    public void Mo2ProfilesComeFromTheInstancesProfilesFolder()
    {
        using var tree = new TempTree();
        var ini = TestMo2.Instance(tree, "", "[Settings]\nprofiles_directory=%BASE_DIR%/elsewhere\n");
        tree.File("MO2/elsewhere/Main/modlist.txt");
        tree.Dir("MO2/elsewhere/Empty");

        ProfileFolders.ForMo2(ini).ShouldBe(["Main"]);
        ProfileFolders.ForMo2(tree.Path("MO2/elsewhere")).ShouldBeEmpty();
    }
}
