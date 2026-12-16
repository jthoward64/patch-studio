// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Export;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

/// <summary>What writers write into memory is byte for byte what writing the file did, and stays in the data folder.</summary>
public sealed class MemoryFilesTests
{
    [Fact]
    public void LinesAndTextAreTheBytesTheFileWritersGaveAndAPathIsOneFileWhateverItsCaseOrSlashes()
    {
        using var tree = new TempTree();
        string[] lines = ["; Written by PatchStudio", "Keyword = Été|Armor", ""];
        File.WriteAllLines(tree.Path("lines.ini"), lines);
        File.WriteAllText(tree.Path("text.json"), "{ \"ü\": 1 }\n");
        var files = new MemoryFiles();

        files.WriteLines("SKSE/Plugins/lines.ini", lines);
        files.WriteText("text.json", "{ \"ü\": 1 }\n");
        files.WriteLines("skse\\plugins\\LINES.ini", lines);

        files.Read("SKSE/Plugins/lines.ini").ShouldBe(File.ReadAllBytes(tree.Path("lines.ini")));
        files.Read("text.json").ShouldBe(File.ReadAllBytes(tree.Path("text.json")));
        files.Files.Keys.ShouldBe(["skse/plugins/LINES.ini", "text.json"], ignoreOrder: true);
    }

    [Theory]
    [InlineData("../Other.ini")]
    [InlineData("SKSE/../../Other.ini")]
    [InlineData("/etc/Other.ini")]
    [InlineData("C:\\Other.ini")]
    [InlineData("C:Other.ini")]
    [InlineData("SKSE/../Other.ini")]
    [InlineData("./Other.ini")]
    [InlineData("SKSE//Other.ini")]
    [InlineData("SKSE/")]
    [InlineData("")]
    public void APathLeadingOutOfTheDataFolderIsRefused(string path) =>
        Should.Throw<ArgumentException>(() => new MemoryFiles().Write(path, [1]));
}
