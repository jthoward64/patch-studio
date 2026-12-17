// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Synthesis;
using Shouldly;

namespace PatchStudio.Core.Tests.Synthesis;

public sealed class FolderVersionsTests
{
    [Fact]
    public void APatcherFolderDeletedAndMadeAgainHasTheVersionOfWhatItHoldsNowAndAfterEachChangeToIt()
    {
        using var tree = new TempTree();
        var folder = tree.Dir("patcher");
        tree.File("patcher/P.csproj", "<Project />");
        var first = FolderVersions.Of(folder, "P.csproj");
        FolderVersions.Of(folder, "P.csproj").ShouldBe(first);

        Directory.Delete(folder, recursive: true);
        tree.Dir("patcher");
        tree.File("patcher/P.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />");
        Thread.Sleep(200);

        FolderVersions.Of(folder, "P.csproj").ShouldBe(PatcherBuild.Version(folder, "P.csproj"));
        FolderVersions.Of(folder, "P.csproj").ShouldNotBe(first);
        tree.File("patcher/Program.cs", "class P;");
        Thread.Sleep(200);

        FolderVersions.Of(folder, "P.csproj").ShouldBe(PatcherBuild.Version(folder, "P.csproj"));
    }
}
