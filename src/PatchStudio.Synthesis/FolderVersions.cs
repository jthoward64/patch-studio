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

    // kept for the app's life, one per folder asked about; watching again once the folder is made anew or its watcher fails, and working the version
    // out every time while it cannot watch
    private sealed class Watched(string folder)
    {
        private readonly Lock _gate = new();
        private FileSystemWatcher? _watcher;
        // the folder's own write time when watching started, which a folder made anew does not share
        private DateTime _watching;
        private long _changes;
        private int _failed;
        private Seen? _known;

        public string Version(string project)
        {
            lock (_gate)
            {
                var stamp = Directory.GetLastWriteTimeUtc(folder);
                if (_watcher is null || Volatile.Read(ref _failed) != 0 || stamp != _watching)
                {
                    Watch(stamp);
                }
                var changes = Interlocked.Read(ref _changes);
                if (_watcher is not null && _known is { } known && known.Changes == changes)
                {
                    return known.Version;
                }
                var version = PatcherBuild.Version(folder, project);
                _known = new Seen(changes, version);
                return version;
            }
        }

        private void Watch(DateTime stamp)
        {
            _watcher?.Dispose();
            (_watcher, _known, _watching, _failed) = (null, null, stamp, 0);
            var watcher = new FileSystemWatcher(folder) { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size };
            watcher.Changed += (_, _) => Interlocked.Increment(ref _changes);
            watcher.Created += (_, _) => Interlocked.Increment(ref _changes);
            watcher.Deleted += (_, _) => Interlocked.Increment(ref _changes);
            watcher.Renamed += (_, _) => Interlocked.Increment(ref _changes);
            watcher.Error += (_, _) => Volatile.Write(ref _failed, 1);
            try
            {
                watcher.EnableRaisingEvents = true;
                _watcher = watcher;
            }
            catch (IOException)
            {
                watcher.Dispose();
            }
        }
    }
}
