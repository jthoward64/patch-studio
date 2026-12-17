// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace PatchStudio.VirtualFolder;

/// <summary>What the helper answers.</summary>
public enum Answer
{
    /// <summary>The folder is mounted.</summary>
    Ready,

    /// <summary>It cannot be, for a reason given.</summary>
    Failed,

    /// <summary>It cannot be, as what mounts folders is not installed; a reason is given.</summary>
    Missing,

    Changes,
}

/// <summary>What the app and the helper say to each other over the helper's standard input and output: first the folder to mount, answered once it is
/// there or cannot be, then any number of questions for the changes. The helper unmounts and ends when its input does.</summary>
public static class Messages
{
    /// <summary>The app asks what was changed so far.</summary>
    public const byte AskChanges = 1;

    public static BinaryWriter Writer(Stream stream) => new(new BufferedStream(stream, 1 << 16), Encoding.UTF8);

    public static BinaryReader Reader(Stream stream) => new(new BufferedStream(stream, 1 << 16), Encoding.UTF8);

    /// <param name="to">The helper's input.</param>
    /// <param name="folder">The empty folder to mount on.</param>
    /// <param name="copies">An empty folder for the content of files written to.</param>
    /// <param name="files">Each file's path in the folder and what is behind it.</param>
    public static void WriteMount(BinaryWriter to, string folder, string copies, IReadOnlyCollection<(string Path, FolderFile File)> files)
    {
        ArgumentNullException.ThrowIfNull(to);
        ArgumentNullException.ThrowIfNull(files);
        to.Write(folder);
        to.Write(copies);
        to.Write(files.Count);
        foreach (var (path, file) in files)
        {
            Write(to, path, file);
        }
        to.Flush();
    }

    /// <summary>The folder to mount on, the folder for copies, and the files, read as they are taken.</summary>
    public static (string Folder, string Copies, IEnumerable<(string Path, FolderFile File)> Files) ReadMount(BinaryReader from)
    {
        ArgumentNullException.ThrowIfNull(from);
        return (from.ReadString(), from.ReadString(), Files(from));
    }

    public static void WriteChanges(BinaryWriter to, FolderChanges changes)
    {
        ArgumentNullException.ThrowIfNull(to);
        ArgumentNullException.ThrowIfNull(changes);
        to.Write((byte)Answer.Changes);
        to.Write(changes.Written.Count);
        foreach (var (path, file) in changes.Written)
        {
            Write(to, path, file);
        }
        to.Write(changes.Deleted.Count);
        foreach (var path in changes.Deleted)
        {
            to.Write(path);
        }
        to.Flush();
    }

    /// <summary>The changes, after their <see cref="Answer.Changes"/>.</summary>
    public static FolderChanges ReadChanges(BinaryReader from)
    {
        ArgumentNullException.ThrowIfNull(from);
        var written = new Dictionary<string, FolderFile>(StringComparer.OrdinalIgnoreCase);
        for (var left = from.ReadInt32(); left > 0; left--)
        {
            var (path, file) = Read(from);
            written[path] = file;
        }
        var deleted = new string[from.ReadInt32()];
        for (var i = 0; i < deleted.Length; i++)
        {
            deleted[i] = from.ReadString();
        }
        return new FolderChanges(written, deleted);
    }

    private static IEnumerable<(string Path, FolderFile File)> Files(BinaryReader from)
    {
        for (var left = from.ReadInt32(); left > 0; left--)
        {
            yield return Read(from);
        }
    }

    private static void Write(BinaryWriter to, string path, FolderFile file)
    {
        to.Write(path);
        to.Write(file.Real);
        to.Write(file.Written?.ToUniversalTime().Ticks ?? -1);
    }

    private static (string Path, FolderFile File) Read(BinaryReader from) =>
        (from.ReadString(), new FolderFile(from.ReadString(), from.ReadInt64() is >= 0 and var ticks ? new DateTime(ticks, DateTimeKind.Utc) : null));
}
