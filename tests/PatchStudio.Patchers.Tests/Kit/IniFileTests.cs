// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

/// <summary>Each expectation is what SimpleIni 4.26 (CLibUtil detail/SimpleIni.h) gave for the same text, compiled and run.</summary>
public sealed class IniFileTests
{
    [Fact]
    public void KeysAfterAHeaderWithoutItsBracketFallInASectionNamedThroughTheNextKey() =>
        Sections("Top = 1\n[Real]\nA = 2\n[Broken\nB = 3\nC = 4\n[Next]\nD = 5\n", keyOnly: false)
            .ShouldBe([("", "Top"), ("Real", "A"), ("Broken\nB", "B C"), ("Next", "D")]);

    [Fact]
    public void ACommentBeforeTheNextKeyEndsTheNameRawLineEndsAndSpacesKept() =>
        Sections("[Real]\r\nA = 2\r\n[  Broken \r\n; note\r\n\r\n  B  = 3\r\nC=4\r\n", keyOnly: false)
            .ShouldBe([("Real", "A"), ("Broken \r\n; note", "B C")]);

    [Fact]
    public void ACommentBlockEndsTheNameAtItsLastLine() =>
        Sections("[Forms]\nX|Y\n[Transforms\n; c1\n; c2\nZ|scale\n", keyOnly: true)
            .ShouldBe([("Forms", "X|Y"), ("Transforms\n; c1\n; c2", "Z|scale")]);

    [Fact]
    public void AKeyOnlyLineEndsTheNameWhereKeyOnlyLinesCount() =>
        Sections("[Forms]\nX|Y\n[Transforms\nZ|scale\nW|scale\n", keyOnly: true)
            .ShouldBe([("Forms", "X|Y"), ("Transforms\nZ|scale", "Z|scale W|scale")]);

    private static List<(string, string)> Sections(string text, bool keyOnly)
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE);
        modlist.Files["A.ini"] = text;
        return [.. IniFile.Read(modlist, "A.ini", keyOnly).Where(s => s.Entries.Count > 0).Select(s => (s.Name, string.Join(' ', s.Entries.Select(e => e.Key))))];
    }
}
