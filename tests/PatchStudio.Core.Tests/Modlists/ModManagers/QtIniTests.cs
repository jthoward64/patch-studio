// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.ModManagers;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.ModManagers;

public sealed class QtIniTests
{
    [Fact]
    public void UnwrapsByteArray() =>
        QtIni.Parse(["[General]", @"gamePath=@ByteArray(C:\\Games\\Skyrim Special Edition)"])
            .Get("General/gamePath").ShouldBe(@"C:\Games\Skyrim Special Edition");

    // as QSettings writes the path's UTF-8 bytes
    [Fact]
    public void AByteArrayPathIsReadAsUtf8() =>
        QtIni.Parse(["[General]", @"gamePath=@ByteArray(C:\\Spi\xc3\xabl\\Skyrim)"]).Get("General/gamePath").ShouldBe("C:\\Spi\u00ebl\\Skyrim");

    [Fact]
    public void KeysBeforeAnySectionAreGeneral() =>
        QtIni.Parse(["gameName=Skyrim Special Edition"]).Get("General/gameName").ShouldBe("Skyrim Special Edition");

    [Fact]
    public void BackslashInKeyIsPathSeparator() =>
        QtIni.Parse(["[installedFiles]", @"1\modid=46311"]).Get("installedFiles/1/modid").ShouldBe("46311");

    [Fact]
    public void PercentEscapesInKey() =>
        QtIni.Parse(["%U0041%62=1"]).Get("General/Ab").ShouldBe("1");

    [Fact]
    public void QuotedValueKeepsCommaAndSpaces() =>
        QtIni.Parse(["category=\"-1, \""]).Get("General/category").ShouldBe("-1, ");

    [Fact]
    public void UnquotedTrailingSpacesAreTrimmed() =>
        QtIni.Parse(["version=1.0   "]).Get("General/version").ShouldBe("1.0");

    [Fact]
    public void UnquotedCommaJoinsListItems() =>
        QtIni.Parse(["list=a,b ,  c"]).Get("General/list").ShouldBe("a, b, c");

    [Fact]
    public void DecodesEscapes() =>
        QtIni.Parse([@"v=\x41\102\t\""\\"]).Get("General/v").ShouldBe("AB\t\"\\");

    [Fact]
    public void LastDuplicateWins() =>
        QtIni.Parse(["a=1", "a=2"]).Get("General/a").ShouldBe("2");

    [Fact]
    public void MissingKeyIsNull() =>
        QtIni.Parse(["a=1"]).Get("General/b").ShouldBeNull();

    [Fact]
    public void ListValuesKeepTheirItems() =>
        QtIni.Parse(["skip=.mohidden, \".a,b\""]).GetList("General/skip").ShouldBe([".mohidden", ".a,b"]);

    [Fact]
    public void ScalarIsOneItemList() =>
        QtIni.Parse(["skip=.git"]).GetList("General/skip").ShouldBe([".git"]);

    [Fact]
    public void InvalidIsEmptyList() =>
        QtIni.Parse(["skip=@Invalid()"]).GetList("General/skip").ShouldBeEmpty();
}
