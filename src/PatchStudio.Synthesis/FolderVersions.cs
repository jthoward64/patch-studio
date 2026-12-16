// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;

namespace PatchStudio.Synthesis;

/// <summary>The version a folder's patcher builds as, worked out again only once something in the folder changed.</summary>
internal static class FolderVersions
{
    private static readonly ConcurrentDictionary<(string Folder, string Project), Watched> Known = new();

    public static string Of(string folder, string project) => Known.GetOrAdd((folder, project), k => new Watched(k.Folder)).Version(project);

    private sealed record Seen(long Changes, string Version);

    // kept for the app's life, one per folder asked about
    private sealed class Watched : IDisposable
    {
        private readonly string _folder;
        private readonly FileSystemWatcher _watcher;
        private long _changes;
        private Seen? _known;

        public Watched(string folder)
        {
            _folder = folder;
            _watcher = new FileSystemWatcher(folder) { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size };
            _watcher.Changed += (_, _) => Interlocked.Increment(ref _changes);
            _watcher.Created += (_, _) => Interlocked.Increment(ref _changes);
            _watcher.Deleted += (_, _) => Interlocked.Increment(ref _changes);
            _watcher.Renamed += (_, _) => Interlocked.Increment(ref _changes);
            _watcher.Error += (_, _) => Interlocked.Increment(ref _changes);
            _watcher.EnableRaisingEvents = true;
        }

        public void Dispose() => _watcher.Dispose();

        public string Version(string project)
        {
            var changes = Interlocked.Read(ref _changes);
            if (Volatile.Read(ref _known) is { } known && known.Changes == changes)
            {
                return known.Version;
            }
            var version = PatcherBuild.Version(_folder, project);
            Volatile.Write(ref _known, new Seen(changes, version));
            return version;
        }
    }
}
