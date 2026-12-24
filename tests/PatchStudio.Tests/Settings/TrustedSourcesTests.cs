// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Settings;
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
    public void AProgramIsTrustedOnlyWithItsPathAndArguments()
    {
        using var tree = new TempTree();
        var path = tree.Path("sources.xml");
        CustomProgram program = new("Mine", "/bin/sh", "-c \"a\tb\" <&");
        var sources = TrustedSources.Load(path);
        sources.Keep("/patchers/b");
        sources.Keep(program);

        var again = TrustedSources.Load(path);
        (again.Has(program with { Name = "Other" }), again.Has("/patchers/b")).ShouldBe((true, true));
        (again.Has(program with { Arguments = "-c b" }), again.Has(program with { Path = "/bin/bash" }), again.Has("/bin/sh")).ShouldBe((false, false, false));
    }

    [Fact]
    public void AFileThatDoesNotReadTrustsNothing()
    {
        using var tree = new TempTree();
        TrustedSources.Load(tree.File("sources.xml", "<sources><source>/a</source></sources>")).Has("/a").ShouldBeFalse();
    }
}
