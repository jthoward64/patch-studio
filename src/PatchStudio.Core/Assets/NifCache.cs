// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using NiflySharp;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Assets;

/// <summary>Meshes parsed lately, so the readers of one record's meshes, its geometry and its heel height, parse each once.</summary>
/// <remarks>Two generations bound it: once the newer holds <see cref="Generation"/> bytes of files, it becomes the older and the older is let go.</remarks>
public static class NifCache
{
    private const long Generation = 256L << 20;

    private static readonly ConditionalWeakTable<ModlistContext, ByteGenerations<string, NifFile>> Caches = [];

    /// <summary>Reads a mesh from the data folder, parsed once while it stays cached; the default when the data folder lacks it.</summary>
    /// <param name="modlist">The modlist whose data folder holds it.</param>
    /// <param name="path">Relative to the data folder.</param>
    /// <param name="read">What to read from it; one thread reads a file at a time.</param>
    /// <param name="mod">A mod whose own copy is read where it has one, enabled or not; null for the copy the game loads.</param>
    /// <exception cref="InvalidDataException">The mesh does not parse.</exception>
    public static T? Use<T>(ModlistContext modlist, string path, Func<NifFile, T> read, string? mod = null)
    {
        var cache = Caches.GetValue(modlist, _ => new ByteGenerations<string, NifFile>(Generation, StringComparer.OrdinalIgnoreCase));
        var key = mod is null ? path : $"{mod}>{path}";
        if (!cache.TryGet(key, out var file))
        {
            using var stream = modlist.ReadFile(path, mod);
            if (stream is null)
            {
                return default;
            }
            file = cache.GetOrAdd(key, Load(stream, path));
            cache.Charge(stream.Length);
        }
        lock (file)
        {
            return read(file);
        }
    }

    private static NifFile Load(Stream stream, string path)
    {
        try
        {
            return NifFiles.Load(stream);
        }
        catch (ProblemException e) when (e.Problem is UnreadableFile { Path: null } unreadable)
        {
            throw new ProblemException(unreadable with { Path = path }, e);
        }
    }
}
