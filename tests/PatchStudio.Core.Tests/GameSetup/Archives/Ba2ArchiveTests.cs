// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.GameSetup.Archives;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup.Archives;

public sealed class Ba2ArchiveTests
{
    [Fact]
    public void ListsAndOpensStoredAndCompressedFiles()
    {
        using var tree = new TempTree();
        var path = tree.Path("test.ba2");
        TestBa2.Write(path, [(@"Meshes\a.nif", "stored"), ("*Strings/Skyrim_english.STRINGS", "compressed text")]);

        var archive = new Ba2Archive(path);

        archive.Files.ShouldBe(["Meshes/a.nif", "Strings/Skyrim_english.STRINGS"]);
        Read(archive, "meshes/A.NIF").ShouldBe("stored");
        Read(archive, @"strings\skyrim_english.strings").ShouldBe("compressed text");
    }

    [Fact]
    public void TextureArchivesListButDoNotOpenYet()
    {
        using var tree = new TempTree();
        var path = tree.Path("textures.ba2");
        TestBa2.Write(path, [("textures/t.dds", "")], type: "DX10");

        var archive = new Ba2Archive(path);

        archive.Files.ShouldBe(["textures/t.dds"]);
        Should.Throw<NotSupportedException>(() => archive.Open("textures/t.dds"));
    }

    [Fact]
    public void RejectsWhatIsNotBa2()
    {
        using var tree = new TempTree();
        Should.Throw<InvalidDataException>(() => new Ba2Archive(tree.File("x.ba2", "not an archive at all")));
    }

    private static string Read(Ba2Archive archive, string path)
    {
        using var reader = new StreamReader(archive.Open(path));
        return reader.ReadToEnd();
    }
}
