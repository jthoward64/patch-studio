// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;
using PatchStudio.Core.Modlists.Archives;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Archives;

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
    public void TextureArchivesOpenTheirTexturesAsDds()
    {
        using var tree = new TempTree();
        var path = tree.Path("textures.ba2");
        byte[] pixels = [.. Enumerable.Repeat<byte[]>([10, 20, 30, 255], 16).SelectMany(p => p)];
        TestBa2.WriteTextures(path, [(@"Textures\a_d.dds", 4, 4, 87, 1, pixels)]);

        var archive = new Ba2Archive(path);
        var image = DdsImage.Decode(archive.Open("textures/A_D.dds"));

        archive.Files.ShouldBe(["Textures/a_d.dds"]);
        (image.Width, image.Height).ShouldBe((4, 4));
        image.Bgra.ToArray().ShouldBe(pixels);
    }

    [Fact]
    public void TellsAnArchivesVersionAndWhetherItHoldsTexturesByItsHeader()
    {
        using var tree = new TempTree();
        TestBa2.Write(tree.Path("General.ba2"), [("a.txt", "a")]);
        TestBa2.WriteTextures(tree.Path("Textures.ba2"), [("t.dds", 4, 4, 87, 1, new byte[64])]);
        tree.File("Other.ba2", "not an archive");

        Ba2Archive.Header(tree.Path("General.ba2")).ShouldBe((8u, false));
        Ba2Archive.Header(tree.Path("Textures.ba2")).ShouldBe((8u, true));
        Ba2Archive.Header(tree.Path("Other.ba2")).ShouldBeNull();
    }

    [Fact]
    public void RejectsWhatIsNotBa2()
    {
        using var tree = new TempTree();
        var path = tree.File("x.ba2", "not an archive at all");
        Should.Throw<ProblemException>(() => new Ba2Archive(path)).Problem.ShouldBe(new UnreadableFile(path, FileKind.Ba2, FileFault.WrongFormat));
    }

    private static string Read(Ba2Archive archive, string path)
    {
        using var reader = new StreamReader(archive.Open(path));
        return reader.ReadToEnd();
    }
}
