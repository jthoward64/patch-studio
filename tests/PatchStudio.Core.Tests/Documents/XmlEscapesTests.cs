// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml;
using PatchStudio.Core.Documents;
using Shouldly;

namespace PatchStudio.Core.Tests.Documents;

public sealed class XmlEscapesTests
{
    [Theory]
    [InlineData("[Mod] Minuteman (CC)")]
    [InlineData("x\u001Dy")]
    [InlineData("\0\u0001\u000B￾")]
    [InlineData(@"\u001D written out")]
    [InlineData(@"ends in a backslash\")]
    [InlineData(@"two\\ and \\u")]
    [InlineData("a backslash before \\\u0001, \\\uD800 and \\😀")]
    [InlineData("😀 and a lone \uD800")]
    public void AnyTextComesBackExactlyAndIsWrittenInCharactersXml10Holds(string text)
    {
        var escaped = XmlEscapes.Escape(text);

        XmlConvert.VerifyXmlChars(escaped).ShouldBe(escaped);
        XmlEscapes.Unescape(escaped).ShouldBe(text);
    }

    [Fact]
    public void PathsAndTextWithoutControlCharactersAreWrittenAsTheyAre()
    {
        XmlEscapes.Escape(@"meshes\armor\iron\cuirass.nif").ShouldBe(@"meshes\armor\iron\cuirass.nif");
        XmlEscapes.Escape("x\u001Dy").ShouldBe(@"x\u001Dy");
    }

    [Fact]
    public void AFailedWriteLeavesTheOldFileAndNoTemporaryOne()
    {
        using var tree = new TempTree();
        var path = tree.File("item.xml", "old");

        Should.Throw<InvalidOperationException>(() => AtomicFile.Write(path, stream =>
        {
            stream.WriteByte(1);
            throw new InvalidOperationException("half written");
        }));

        File.ReadAllText(path).ShouldBe("old");
        Directory.GetFileSystemEntries(tree.Root).ShouldBe([path]);
    }

    [Fact]
    public void TwoWritesOfOneFileAtOnceBothFinishAndLeaveOneWhole()
    {
        using var tree = new TempTree();
        var path = tree.File("item.xml", "old");

        AtomicFile.Write(path, stream =>
        {
            stream.Write("first"u8);
            AtomicFile.Write(path, other => other.Write("second"u8));
            File.ReadAllText(path).ShouldBe("second");
        });

        File.ReadAllText(path).ShouldBe("first");
        Directory.GetFileSystemEntries(tree.Root).ShouldBe([path]);
    }
}
