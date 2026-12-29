// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using PatchStudio.VirtualFolder;

namespace PatchStudio.Tools;

/// <summary>Has a program go on from what the last run of a layer whose files count only together gave, and lays out what comes of it.</summary>
public static class NextBuild
{
    // names the build the kept data goes with; there only while that is whole
    private const string Mark = "built";

    /// <summary>Whether what a layer's build kept goes with its files in the mod.</summary>
    /// <param name="kept">The folder it was kept in.</param>
    /// <param name="part">What the mod has of the layer; null for nothing.</param>
    public static bool GoesOn(string kept, BuiltPart? part) => Path.Combine(kept, Mark) is var mark && part is not null && File.Exists(mark) && File.ReadAllText(mark) == part.Recipe;

    /// <summary>The files the mod has of a layer, as they were built; those gone from it are left out.</summary>
    /// <param name="part">What it has.</param>
    /// <param name="mod">Its folder.</param>
    public static IEnumerable<(string Path, FolderFile File)> FilesOf(BuiltPart part, string mod)
    {
        ArgumentNullException.ThrowIfNull(part);
        return part.Files.Select(f => (f.Key, new FolderFile(Path.Combine(mod, f.Key), f.Value.Written))).Where(f => File.Exists(f.Item2.Real));
    }

    /// <summary>The files in a folder a run went on in.</summary>
    /// <param name="before">Those it had.</param>
    /// <param name="changes">What the run did there.</param>
    public static Dictionary<string, FolderFile> After(IEnumerable<(string Path, FolderFile File)> before, FolderChanges changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        var gone = changes.Deleted.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var files = before.Where(f => !gone.Contains(f.Path)).ToDictionary(f => f.Path, f => f.File, StringComparer.OrdinalIgnoreCase);
        foreach (var (path, file) in changes.Written)
        {
            files[path] = file;
        }
        return files;
    }

    /// <summary>What the mod is to have of a layer: a file left as it was there stays, and the others are moved to a folder laid out like the data folder.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="files">The files, by path in the data folder.</param>
    /// <param name="was">What it has; null for nothing.</param>
    /// <param name="mod">Its folder.</param>
    /// <param name="made">The folder they are moved to.</param>
    /// <param name="cancel">Stops it.</param>
    public static BuiltPart Part(string layer, IReadOnlyCollection<KeyValuePair<string, FolderFile>> files, BuiltPart? was, string mod, string made, CancellationToken cancel)
    {
        var part = new ConcurrentDictionary<string, LayerFile>(StringComparer.OrdinalIgnoreCase);
        Parallel.ForEach(files, new ParallelOptions { CancellationToken = cancel, MaxDegreeOfParallelism = 8 }, file =>
        {
            var path = file.Key.Replace('\\', '/');
            if (was?.Files.GetValueOrDefault(path) is { } same && file.Value.Real == Path.Combine(mod, path))
            {
                part[path] = same;
                return;
            }
            var target = Path.Combine(made, path);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Move(file.Value.Real, target);
            if (file.Value.Written is { } written)
            {
                File.SetLastWriteTimeUtc(target, written);
            }
            part[path] = LayerFile.Of(target);
        });
        return new BuiltPart(Guid.NewGuid().ToString("N"), part.ToDictionary(StringComparer.OrdinalIgnoreCase)) { Layer = layer };
    }

    /// <summary>Keeps files for the next run in place of what was kept, which counts only once all of them are there.</summary>
    /// <param name="kept">The folder.</param>
    /// <param name="files">The files, by path in it; one that is there already stays.</param>
    /// <param name="recipe">The build they go with.</param>
    public static void Keep(string kept, IEnumerable<(string Path, string Real)> files, string recipe)
    {
        ArgumentNullException.ThrowIfNull(files);
        var mark = Path.Combine(Directory.CreateDirectory(kept).FullName, Mark);
        File.Delete(mark);
        HashSet<string> stay = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var (path, real) in files)
        {
            var target = Path.Combine(kept, path);
            stay.Add(target);
            if (real != target)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Move(real, target, overwrite: true);
            }
        }
        foreach (var old in Directory.EnumerateFiles(kept, "*", SearchOption.AllDirectories).Where(f => !stay.Contains(f)).ToList())
        {
            File.Delete(old);
        }
        File.WriteAllText(mark, recipe);
    }

    /// <summary>The files kept, by path in the folder.</summary>
    public static IEnumerable<(string Path, string Real)> Kept(string kept) =>
        Directory.EnumerateFiles(kept, "*", SearchOption.AllDirectories).Select(f => (Path.GetRelativePath(kept, f), f)).Where(f => f.Item1 != Mark);
}
