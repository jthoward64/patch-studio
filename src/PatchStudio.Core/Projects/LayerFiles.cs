// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using PatchStudio.Contract;

namespace PatchStudio.Core.Projects;

/// <summary>The files a generated layer holds besides records: a list of them by their path in the data folder, their content left on disk.</summary>
/// <param name="list">The files, by path with forward slashes.</param>
/// <param name="content">Where they are; null for none.</param>
public sealed class LayerFiles(IReadOnlyDictionary<string, LayerFile> list, ILayerContent? content) : IEquatable<LayerFiles>
{
    private const int AtOnce = 8;

    public static LayerFiles None { get; } = new(new Dictionary<string, LayerFile>(), null);

    public IReadOnlyDictionary<string, LayerFile> List => list;

    public int Count => list.Count;

    /// <summary>Where the files are; null for none.</summary>
    public ILayerContent? Content => content;

    /// <summary>Takes files a run wrote into a new layer's folder, reading each once; a path leading out of the data folder is left out.</summary>
    /// <param name="written">The files, by their path in the data folder.</param>
    /// <param name="own">The folder of those the run wrote itself, which are moved; any other is copied.</param>
    /// <param name="folder">The layer's folder, empty.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    public static LayerFiles Take(IReadOnlyDictionary<string, WrittenFile> written, string own, LayerFolder folder, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(written);
        ArgumentNullException.ThrowIfNull(folder);
        var (root, mine) = (folder.Location, Path.GetFullPath(own) + Path.DirectorySeparatorChar);
        ConcurrentDictionary<string, LayerFile> taken = new(StringComparer.OrdinalIgnoreCase);
        Each(written.Where(w => Export.MemoryFiles.Inside(w.Key)), file =>
        {
            var (path, target) = (file.Key.Replace('\\', '/'), Path.Combine(root, file.Key.Replace('\\', '/')));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            if (Path.GetFullPath(file.Value.Real).StartsWith(mine, StringComparison.Ordinal))
            {
                File.Move(file.Value.Real, target);
            }
            else
            {
                File.Copy(file.Value.Real, target);
            }
            Writable(target);
            if (file.Value.Written is { } at)
            {
                File.SetLastWriteTimeUtc(target, at);
            }
            taken[path] = LayerFile.Of(target);
        }, cancel);
        return taken.IsEmpty ? None : new LayerFiles(taken.ToDictionary(StringComparer.OrdinalIgnoreCase), folder);
    }

    /// <summary>Opens a file to read it.</summary>
    /// <returns>As <see cref="ILayerContent.Read"/>; <see cref="LayerFileGone"/> for a file not listed.</returns>
    public Result<Stream> Open(string path) => Read<Stream>(path, File.OpenRead);

    /// <summary>Copies a file over the target, with its time.</summary>
    /// <returns>Why it could not be, as <see cref="Open"/>; null once it is.</returns>
    public Problem? CopyTo(string path, string target)
    {
        var copied = Read(path, real =>
        {
            File.Copy(real, target, overwrite: true);
            Writable(target);
            File.SetLastWriteTimeUtc(target, list[path].Written);
            return new FileInfo(target).Length == list[path].Size;
        });
        return !copied.TryGet(out var whole, out var problem) ? problem : whole ? null : new LayerFileChanged(path);
    }

    /// <summary>Keeps the files' content until disposed; null for none.</summary>
    public IDisposable? Hold() => content?.Hold();

    /// <summary>Keeps every file at a path on disk until disposed.</summary>
    /// <returns>As <see cref="Open"/> when any file is gone or changed.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000", Justification = "the caller disposes what it is given")]
    public Result<PinnedFiles> Pin()
    {
        if (content is null)
        {
            return Result.Ok(new PinnedFiles(new Dictionary<string, (string, LayerFile)>(), null));
        }
        var pinned = content.Pin();
        ConcurrentBag<string> apart = [];
        Each(list, file =>
        {
            var real = pinned.PathOf(file.Key);
            if (!File.Exists(real) || !file.Value.Is(real))
            {
                apart.Add(file.Key);
            }
        });
        if (apart.Min(StringComparer.Ordinal) is { } first)
        {
            var there = File.Exists(pinned.PathOf(first));
            pinned.Dispose();
            return there ? new LayerFileChanged(first) : new LayerFileGone(first);
        }
        return Result.Ok(new PinnedFiles(list.ToDictionary(f => f.Key, f => (pinned.PathOf(f.Key), f.Value), StringComparer.OrdinalIgnoreCase), pinned));
    }

    /// <summary>Puts the files into a project's folder, where they are from then on: renamed there when they can be, else copied, each copy read back. One
    /// gone or changed is left out, and reads as gone.</summary>
    /// <param name="target">The folder for them, whose parent exists.</param>
    internal void KeepAt(string target)
    {
        if (content is not LayerFolder folder || folder.Location == target || (!Directory.Exists(target) && folder.MoveTo(target)))
        {
            return;
        }
        Directory.CreateDirectory(target);
        Each(list.Where(f => !f.Value.Is(Path.Combine(target, f.Key))), file =>
        {
            var copy = Path.Combine(target, file.Key);
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            if (CopyTo(file.Key, copy) is not null || LayerFile.HashOf(copy) == file.Value.Sha256)
            {
                return;
            }
            File.Delete(copy);
            if (Read(file.Key, LayerFile.HashOf).TryGet(out var hash, out _) && hash == file.Value.Sha256)
            {
                throw new IOException($"The copy of {file.Key} at {copy} is not what was copied");
            }
        });
        folder.Settle(target);
    }

    private Result<T> Read<T>(string path, Func<string, T> read) =>
        content is not null && list.TryGetValue(path, out var file) ? content.Read(path, file, read) : new LayerFileGone(path);

    // a copy of a read-only file is the layer's to replace and remove
    private static void Writable(string path)
    {
        var file = new FileInfo(path);
        if (file.IsReadOnly)
        {
            file.IsReadOnly = false;
        }
    }

    private static void Each<T>(IEnumerable<KeyValuePair<string, T>> files, Action<KeyValuePair<string, T>> each, CancellationToken cancel = default)
    {
        try
        {
            Parallel.ForEach(files, new ParallelOptions { MaxDegreeOfParallelism = AtOnce, CancellationToken = cancel }, each);
        }
        catch (AggregateException failed)
        {
            ExceptionDispatchInfo.Throw(failed.InnerExceptions[0]);
        }
    }

    /// <summary>Whether both list the same files; where they are does not count.</summary>
    public bool Equals(LayerFiles? other) =>
        ReferenceEquals(this, other) || (other is not null && Count == other.Count && list.All(f => other.List.TryGetValue(f.Key, out var same) && same == f.Value));

    public override bool Equals(object? obj) => Equals(obj as LayerFiles);

    public override int GetHashCode() => Count;
}
