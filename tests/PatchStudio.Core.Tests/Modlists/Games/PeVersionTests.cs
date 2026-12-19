// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Games;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Games;

public sealed class PeVersionTests
{
    [Fact]
    public void ReadsTheFileVersionFromTheVersionResourceAndNothingFromAFileWithoutOne()
    {
        using var tree = new TempTree();
        File.WriteAllBytes(tree.Path("Fallout4.exe"), TestDll.Executable(new Version(1, 11, 240, 3)));
        File.WriteAllBytes(tree.Path("Bare.exe"), TestDll.Executable(null));
        tree.File("Text.exe", "not a program");

        PeVersion.Of(tree.Path("Fallout4.exe")).ShouldBe(new Version(1, 11, 240, 3));
        PeVersion.Of(tree.Path("Bare.exe")).ShouldBeNull();
        PeVersion.Of(tree.Path("Text.exe")).ShouldBeNull();
    }
}
