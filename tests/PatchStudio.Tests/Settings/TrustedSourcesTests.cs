// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Settings;
using Shouldly;

namespace PatchStudio.Tests.Settings;

public sealed class TrustedSourcesTests
{
    [Fact]
    public void ATrustedSourceIsTrustedTheNextTimeAndOneSpelledOtherwiseIsNot()
    {
        using var tree = new TempTree();
        var path = tree.Path("sources.xml");
        var sources = TrustedSources.Load(path);
        sources.Has("https://example.invalid/a").ShouldBeFalse();
        sources.Keep("https://example.invalid/a");
        sources.Keep("/patchers/b");

        var again = TrustedSources.Load(path);
        (again.Has("https://example.invalid/a"), again.Has("/patchers/b"), again.Has("https://example.invalid/A")).ShouldBe((true, true, false));
    }

    [Fact]
    public void AFileThatDoesNotReadTrustsNothing()
    {
        using var tree = new TempTree();
        TrustedSources.Load(tree.File("sources.xml", "<sources><source>/a</source></sources>")).Has("/a").ShouldBeFalse();
    }
}
