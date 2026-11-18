// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using NiflySharp;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Assets;

/// <summary>Meshes parsed lately, so the readers of one record's meshes, its geometry and its heel height, parse each once.</summary>
/// <remarks>Two generations bound it: once the newer holds <see cref="Generation"/> bytes of files, it becomes the older and the older is let go.</remarks>
public static class NifCache
{
    private const long Generation = 256L << 20;

    private static readonly ConditionalWeakTable<ModlistContext, Generations> Caches = [];

    /// <summary>Reads a mesh from the data folder, parsed once while it stays cached; the default when the data folder lacks it.</summary>
    /// <param name="modlist">The modlist whose data folder holds it.</param>
    /// <param name="path">Relative to the data folder.</param>
    /// <param name="read">What to read from it; one thread reads a file at a time.</param>
    /// <exception cref="InvalidDataException">The mesh does not parse.</exception>
    public static T? Use<T>(ModlistContext modlist, string path, Func<NifFile, T> read)
    {
        var cache = Caches.GetValue(modlist, _ => new Generations());
        if (cache.Find(path) is not { } file)
        {
            using var stream = modlist.ReadFile(path);
            if (stream is null)
            {
                return default;
            }
            file = cache.Add(path, NifFiles.Load(stream), stream.Length);
        }
        lock (file)
        {
            return read(file);
        }
    }

    private sealed class Generations
    {
        private readonly Lock _swap = new();
        private ConcurrentDictionary<string, NifFile> _newer = new(StringComparer.OrdinalIgnoreCase);
        private ConcurrentDictionary<string, NifFile> _older = new(StringComparer.OrdinalIgnoreCase);
        private long _bytes;

        public NifFile? Find(string path)
        {
            if (_newer.TryGetValue(path, out var file))
            {
                return file;
            }
            return _older.TryGetValue(path, out file) ? _newer.GetOrAdd(path, file) : null;
        }

        public NifFile Add(string path, NifFile file, long bytes)
        {
            var kept = _newer.GetOrAdd(path, file);
            if (Interlocked.Add(ref _bytes, bytes) > Generation)
            {
                lock (_swap)
                {
                    if (Interlocked.Read(ref _bytes) > Generation)
                    {
                        (_older, _newer) = (_newer, new(StringComparer.OrdinalIgnoreCase));
                        Interlocked.Exchange(ref _bytes, 0);
                    }
                }
            }
            return kept;
        }
    }
}
