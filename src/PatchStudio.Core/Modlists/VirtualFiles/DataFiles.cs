// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Abstractions;
using System.Text;

namespace PatchStudio.Core.Modlists.VirtualFiles;

/// <summary>File operations: reads in the virtual data folder come from the game's data; everything else is real.</summary>
internal sealed partial class DataFiles(IFileSystem fileSystem, IFile real, GameData data, DataFolderTree tree, VirtualDataPath paths, DataFolderGuard guard) : IFile
{
    private readonly IFile _real = real;
    private readonly GameData _data = data;
    private readonly DataFolderTree _tree = tree;
    private readonly VirtualDataPath _paths = paths;
    private readonly DataFolderGuard _guard = guard;

    public IFileSystem FileSystem { get; } = fileSystem;

    public bool Exists(string? path) => _paths.ToData(path) is { } dataPath ? _tree.TryGetFile(dataPath, out _) : _real.Exists(path);

    public FileSystemStream OpenRead(string path) => Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);

    public FileSystemStream Open(string path, FileMode mode) => Open(path, mode, FileAccess.ReadWrite, FileShare.None);

    public FileSystemStream Open(string path, FileMode mode, FileAccess access) => Open(path, mode, access, FileShare.None);

    public FileSystemStream Open(string path, FileStreamOptions options) =>
        _paths.ToData(path) is null ? _real.Open(path, options) : Open(path, options.Mode, options.Access, options.Share);

    public FileSystemStream Open(string path, FileMode mode, FileAccess access, FileShare share)
    {
        if (_paths.ToData(path) is not { } dataPath)
        {
            return _real.Open(path, mode, access, share);
        }
        if (mode != FileMode.Open || access != FileAccess.Read)
        {
            throw new NotSupportedException($"The virtual data folder is read-only: {path}");
        }
        return _tree.TryGetFile(dataPath, out var file)
            ? new DataFileStream(_data.OpenRead(file), path)
            : throw new FileNotFoundException(null, path);
    }

    public StreamReader OpenText(string path) => _paths.ToData(path) is null ? _real.OpenText(path) : new StreamReader(OpenRead(path));

    public byte[] ReadAllBytes(string path)
    {
        if (_paths.ToData(path) is null)
        {
            return _real.ReadAllBytes(path);
        }
        using var stream = OpenRead(path);
        var bytes = new byte[stream.CanSeek ? stream.Length - stream.Position : 0];
        var read = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
        var next = read == bytes.Length ? stream.ReadByte() : -1;
        if (read == bytes.Length && next < 0)
        {
            return bytes;
        }
        // a file that changed size since it was opened, or a stream that cannot tell its size
        using var copy = new MemoryStream();
        copy.Write(bytes, 0, read);
        if (next >= 0)
        {
            copy.WriteByte((byte)next);
        }
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    public string ReadAllText(string path) => ReadAllText(path, Encoding.UTF8);

    public string ReadAllText(string path, Encoding encoding)
    {
        if (_paths.ToData(path) is null)
        {
            return _real.ReadAllText(path, encoding);
        }
        using var reader = new StreamReader(OpenRead(path), encoding);
        return reader.ReadToEnd();
    }

    public string[] ReadAllLines(string path) => [.. ReadLines(path)];

    public string[] ReadAllLines(string path, Encoding encoding) => [.. ReadLines(path, encoding)];

    public IEnumerable<string> ReadLines(string path) => ReadLines(path, Encoding.UTF8);

    public IEnumerable<string> ReadLines(string path, Encoding encoding) =>
        _paths.ToData(path) is null ? _real.ReadLines(path, encoding) : Lines(OpenRead(path), encoding);

    private static IEnumerable<string> Lines(Stream stream, Encoding encoding)
    {
        using var reader = new StreamReader(stream, encoding);
        while (reader.ReadLine() is { } line)
        {
            yield return line;
        }
    }

    private IFile Real(string member, params ReadOnlySpan<string?> paths) => _guard.Outside(_real, member, paths);
}
