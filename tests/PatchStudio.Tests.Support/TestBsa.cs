// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace PatchStudio.Tests.Support;

/// <summary>Writes Skyrim Special Edition archives.</summary>
public static class TestBsa
{
    private const int Header = 36, FolderRecord = 24, FileRecord = 16;

    /// <param name="path">Where.</param>
    /// <param name="files">Its files, by path in it in lower case, none compressed.</param>
    public static void Write(string path, IEnumerable<(string Name, byte[] Contents)> files)
    {
        var folders = files.Select(f => (Folder: f.Name[..f.Name.LastIndexOf('\\', StringComparison.Ordinal)], Name: f.Name[(f.Name.LastIndexOf('\\', StringComparison.Ordinal) + 1)..], f.Contents))
            .GroupBy(f => f.Folder, StringComparer.Ordinal).OrderBy(g => Hash(g.Key, "")).Select(g => (g.Key, Files: g.OrderBy(f => HashOf(f.Name)).ToList())).ToList();
        var names = folders.Sum(f => f.Files.Sum(n => n.Name.Length + 1));
        var count = folders.Sum(f => f.Files.Count);
        using var file = new BinaryWriter(File.Create(path), Encoding.ASCII);
        file.Write("BSA\0"u8);
        foreach (var value in (int[])[105, Header, 3, folders.Count, count, folders.Sum(f => f.Key.Length + 1), names, 2])
        {
            file.Write(value);
        }
        var blocks = Header + (folders.Count * FolderRecord);
        var at = blocks;
        foreach (var (folder, inside) in folders)
        {
            file.Write(Hash(folder, ""));
            file.Write(inside.Count);
            file.Write(0);
            file.Write((long)(at + names));
            at += folder.Length + 2 + (inside.Count * FileRecord);
        }
        var data = at + names;
        foreach (var (folder, inside) in folders)
        {
            file.Write((byte)(folder.Length + 1));
            file.Write(Encoding.ASCII.GetBytes(folder + '\0'));
            foreach (var (_, name, contents) in inside)
            {
                file.Write(HashOf(name));
                file.Write(contents.Length);
                file.Write(data);
                data += contents.Length;
            }
        }
        foreach (var (_, name, _) in folders.SelectMany(f => f.Files))
        {
            file.Write(Encoding.ASCII.GetBytes(name + '\0'));
        }
        foreach (var (_, _, contents) in folders.SelectMany(f => f.Files))
        {
            file.Write(contents);
        }
    }

    private static ulong HashOf(string file) => Hash(Path.GetFileNameWithoutExtension(file), Path.GetExtension(file));

    // the game looks files up by these
    private static ulong Hash(string name, string extension)
    {
        var low = (uint)(name[^1] | ((name.Length > 2 ? name[^2] : 0) << 8) | (name.Length << 16) | (name[0] << 24));
        low |= extension switch { ".kf" => 0x80u, ".nif" => 0x8000u, ".dds" => 0x8080u, ".wav" => 0x80000000u, _ => 0u };
        static uint Over(IEnumerable<char> text) => text.Aggregate(0u, (hash, c) => unchecked((hash * 0x1003F) + c));
        return ((ulong)unchecked(Over(name.Skip(1).SkipLast(2)) + Over(extension)) << 32) | low;
    }
}
