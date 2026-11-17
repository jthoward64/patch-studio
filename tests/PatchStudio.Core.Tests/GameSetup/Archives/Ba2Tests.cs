// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Core.GameSetup.Archives;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup.Archives;

public sealed class Ba2Tests
{
    [Fact]
    public void ListsNamesFromTheNameTable()
    {
        using var tree = new TempTree();
        var path = tree.Path("test.ba2");
        using (var writer = new BinaryWriter(File.Create(path)))
        {
            writer.Write(Encoding.ASCII.GetBytes("BTDX"));
            writer.Write(8u);
            writer.Write(Encoding.ASCII.GetBytes("GNRL"));
            writer.Write(2u);
            writer.Write(24L + 72);
            writer.Write(new byte[72]);
            foreach (var name in new[] { @"Meshes\a.nif", "Interface/b.swf" })
            {
                writer.Write((ushort)name.Length);
                writer.Write(Encoding.ASCII.GetBytes(name));
            }
        }

        Ba2.ListFiles(path).ShouldBe(["Meshes/a.nif", "Interface/b.swf"]);
    }

    [Fact]
    public void RejectsWhatIsNotBa2()
    {
        using var tree = new TempTree();
        Should.Throw<InvalidDataException>(() => Ba2.ListFiles(tree.File("x.ba2", "not an archive at all")));
    }
}
