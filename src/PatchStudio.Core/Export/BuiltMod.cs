// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <summary>The built files in a project's exported mod, which holds the only copy of them, listed apart from what exports write there.</summary>
/// <param name="folder">The mod's folder.</param>
public sealed class BuiltMod(string folder)
{
    /// <summary>The mod's folder.</summary>
    public string Folder => folder;

    /// <summary>The list's name in the mod's folder.</summary>
    public const string Record = ".patchstudio-built";

    // what the list is to be, there only while files are being replaced
    internal const string Journal = Record + "-next";

    // builds, exports and changes to the project each change built files from a thread of their own
    internal static Lock Changing { get; } = new();

    private string RecordPath => Path.Combine(folder, Record);

    private string JournalPath => Path.Combine(folder, Journal);

    /// <summary>The parts it holds, by key in any case.</summary>
    public IReadOnlyDictionary<string, BuiltPart> Parts => BuiltRecord.Read(RecordPath) ?? BuiltRecord.None;

    /// <summary>The files by the layer that has them built, read where they are.</summary>
    public IReadOnlyDictionary<string, LayerFiles> ByLayer() =>
        Parts.Values.GroupBy(p => p.Layer, StringComparer.Ordinal).ToDictionary(
            l => l.Key,
            l => new LayerFiles(l.SelectMany(p => p.Files).ToDictionary(StringComparer.OrdinalIgnoreCase), new BuiltContent(folder)),
            StringComparer.Ordinal);

    /// <summary>Removes the other built files, but for any changed since it was built.</summary>
    /// <param name="paths">Paths in the data folder, in any case.</param>
    internal void KeepOnly(IEnumerable<string> paths)
    {
        var kept = paths.ToHashSet(StringComparer.OrdinalIgnoreCase);
        Remove(f => !kept.Contains(f));
    }

    /// <summary>Removes built files, but for any changed since it was built.</summary>
    /// <param name="going">Tells them by their paths in the data folder.</param>
    internal void Remove(Func<string, bool> going)
    {
        lock (Changing)
        {
            var parts = Parts;
            var gone = parts.Values.SelectMany(p => p.Files).Where(f => going(f.Key) && f.Value.Is(Path.Combine(folder, f.Key)))
                .Select(f => f.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (gone.Count == 0)
            {
                return;
            }
            foreach (var path in gone)
            {
                Delete(path);
            }
            BuiltRecord.Write(RecordPath, parts
                .Select(p => (p.Key, Part: p.Value with { Files = p.Value.Files.Where(f => !gone.Contains(f.Key)).ToDictionary(StringComparer.OrdinalIgnoreCase) }))
                .Where(p => p.Part.Files.Count > 0 || parts[p.Key].Files.Count == 0)
                .ToDictionary(p => p.Key, p => p.Part, StringComparer.OrdinalIgnoreCase));
        }
    }

    /// <summary>Removes parts with their files, but for files changed since they were built, which stay in their part.</summary>
    /// <returns>The files left.</returns>
    internal IReadOnlyList<string> TakeOut(Func<KeyValuePair<string, BuiltPart>, bool> going)
    {
        lock (Changing)
        {
            var parts = Parts.ToDictionary(StringComparer.OrdinalIgnoreCase);
            var taken = parts.Where(going).ToList();
            if (taken.Count == 0)
            {
                return [];
            }
            List<string> left = [];
            foreach (var (key, part) in taken)
            {
                var edited = part.Files.Where(f => Path.Combine(folder, f.Key) is var real && File.Exists(real) && !f.Value.Is(real)).ToDictionary(StringComparer.OrdinalIgnoreCase);
                foreach (var path in part.Files.Keys.Where(f => !edited.ContainsKey(f)))
                {
                    Delete(path);
                }
                left.AddRange(edited.Keys);
                parts.Remove(key);
                if (edited.Count > 0)
                {
                    parts[key] = part with { Files = edited };
                }
            }
            BuiltRecord.Write(RecordPath, parts);
            return left;
        }
    }

    /// <summary>Moves parts with their files, changed ones too, to another folder on the drive, over any there. Stopped at any point, both list the parts
    /// and each file is in one of them; moving them again either way puts them together.</summary>
    internal void MoveTo(BuiltMod other, IReadOnlyDictionary<string, BuiltPart> moving)
    {
        lock (Changing)
        {
            Directory.CreateDirectory(other.Folder);
            BuiltRecord.Write(other.RecordPath, other.Parts.Where(p => !moving.ContainsKey(p.Key)).Concat(moving).ToDictionary(StringComparer.OrdinalIgnoreCase));
            foreach (var path in moving.Values.SelectMany(p => p.Files.Keys))
            {
                var real = Path.Combine(folder, path);
                if (File.Exists(real))
                {
                    var target = Path.Combine(other.Folder, path);
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Move(real, target, overwrite: true);
                    DropEmptyAbove(path);
                }
            }
            BuiltRecord.Write(RecordPath, Parts.Where(p => !moving.ContainsKey(p.Key)).ToDictionary(StringComparer.OrdinalIgnoreCase));
        }
    }

    /// <summary>Removes the folder and the one it is in when it lists no parts and nothing else is in them.</summary>
    internal void DropEmpty()
    {
        if (!Directory.Exists(folder) || Parts.Count > 0)
        {
            return;
        }
        File.Delete(RecordPath);
        foreach (var empty in new[] { folder, Path.GetDirectoryName(folder)! })
        {
            if (Directory.EnumerateFileSystemEntries(empty).Any())
            {
                return;
            }
            Directory.Delete(empty);
        }
    }

    /// <summary>How each part stands on disk.</summary>
    public IReadOnlyDictionary<string, BuiltState> States() =>
        Parts.AsParallel().Select(p => (p.Key, State: StateOf(p.Value))).ToDictionary(p => p.Key, p => p.State, StringComparer.OrdinalIgnoreCase);

    /// <summary>Puts built parts in and takes others out. Stopped at any point, <see cref="Repair"/> leaves each part as it was, as it was to be, or
    /// gone, never mixed.</summary>
    /// <param name="project">The project it is the mod of.</param>
    /// <param name="made">The folder the new files are in, laid out like the data folder and best on the mod's drive; they are moved out of it. A file the
    /// part has already and that is not there stays as it is.</param>
    /// <param name="changes">The new parts by key, null for one to take out; any other stays. One can take over a file another gives up.</param>
    /// <param name="together">Whether nothing changes unless all of it can.</param>
    /// <returns>Why parts were left as they were: <see cref="BuiltFileEdited"/>, or <see cref="NotOurs"/> for a file in the way that no export wrote.</returns>
    public IReadOnlyList<Problem> Place(Guid project, string made, IReadOnlyDictionary<string, BuiltPart?> changes, bool together = false)
    {
        ArgumentNullException.ThrowIfNull(changes);
        using var changing = Changing.EnterScope();
        if (ExportedMods.Foreign(folder))
        {
            return [new ForeignFolder(folder)];
        }
        Repair();
        var old = Parts;
        var exported = ExportedFolder.Read(folder);
        var problems = new List<Problem>();
        var taken = new List<KeyValuePair<string, BuiltPart?>>();
        HashSet<string> claimed = [with(StringComparer.OrdinalIgnoreCase)];
        var given = Given(old, changes);
        foreach (var change in changes)
        {
            if (InTheWay(old.GetValueOrDefault(change.Key), change.Value, claimed, given, exported) is { } problem)
            {
                problems.Add(problem);
                continue;
            }
            taken.Add(change);
            claimed.UnionWith(change.Value?.Files.Keys ?? []);
        }
        if (taken.Count == 0 || (together && problems.Count > 0))
        {
            return problems;
        }
        if (!ExportedMods.IsExport(folder))
        {
            ExportedFolder.Read(folder).Record(project, [], complete: false);
        }
        var next = old.ToDictionary(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, part) in taken)
        {
            next.Remove(key);
            if (part is not null)
            {
                next[key] = part;
            }
        }
        Disk.Flush(taken.SelectMany(t => t.Value?.Files.Keys ?? []).Select(f => Path.Combine(made, f)).Where(File.Exists).Take(1));
        BuiltRecord.Write(JournalPath, next);
        try
        {
            // removed first: a path that differs only in case is the new file itself on some drives
            foreach (var path in taken.SelectMany(t => old.GetValueOrDefault(t.Key)?.Files.Keys ?? []).Except(taken.SelectMany(t => t.Value?.Files.Keys ?? []), StringComparer.Ordinal))
            {
                Delete(path);
            }
            foreach (var path in taken.SelectMany(t => t.Value?.Files.Keys.Where(f => !Stays(old.GetValueOrDefault(t.Key), t.Value, made, f)) ?? []))
            {
                var target = Path.Combine(folder, path);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                ReplacedFile.Write(target, temporary =>
                {
                    File.Move(Path.Combine(made, path), temporary);
                    return null;
                });
            }
            Finish(next);
            exported.Forget(project, taken.SelectMany(t => t.Value?.Files.Keys ?? []));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Repair();
            throw;
        }
        return problems;
    }

    /// <summary>Settles what a stopped <see cref="Place"/> left; nothing when none was.</summary>
    public void Repair()
    {
        using var changing = Changing.EnterScope();
        if (!File.Exists(JournalPath))
        {
            return;
        }
        ExportedMods.Sweep(folder);
        var old = Parts;
        // one that does not read was never whole, so nothing had been replaced yet
        var next = BuiltRecord.Read(JournalPath) ?? old;
        var settled = new Dictionary<string, BuiltPart>(StringComparer.OrdinalIgnoreCase);
        var dropped = new List<BuiltPart>();
        foreach (var key in old.Keys.Union(next.Keys, StringComparer.OrdinalIgnoreCase))
        {
            var (was, to) = (old.GetValueOrDefault(key), next.GetValueOrDefault(key));
            if (was is not null && was.Equals(to))
            {
                settled[key] = was;
                continue;
            }
            var stands = to is not null && Holds(to) ? to : was is not null && Holds(was) ? was : null;
            if (stands is not null)
            {
                settled[key] = stands;
            }
            dropped.AddRange(new[] { was, to }.OfType<BuiltPart>().Where(p => p != stands));
        }
        var kept = settled.Values.SelectMany(p => p.Files.Keys).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (path, file) in dropped.SelectMany(p => p.Files).Where(f => !kept.Contains(f.Key)))
        {
            if (Same(path, file))
            {
                Delete(path);
            }
        }
        Finish(settled);
    }

    private static bool Stays(BuiltPart? was, BuiltPart part, string made, string path) =>
        was is not null && was.Files.TryGetValue(path, out var file) && file == part.Files[path] && !File.Exists(Path.Combine(made, path));

    // the files parts give up that are theirs still; only of those sure to change, as they take nothing new
    private HashSet<string> Given(IReadOnlyDictionary<string, BuiltPart> old, IReadOnlyDictionary<string, BuiltPart?> changes) =>
    [
        with(StringComparer.OrdinalIgnoreCase),
        .. changes.Where(c => old.TryGetValue(c.Key, out var was) && StateOf(was) != BuiltState.Edited && c.Value?.Files.Keys.Any(f => !was.Files.ContainsKey(f)) != true)
            .SelectMany(c => old[c.Key].Files.Keys.Where(f => c.Value?.Files.ContainsKey(f) != true)),
    ];

    // why a part cannot be put in or taken out; null when it can
    private Problem? InTheWay(BuiltPart? was, BuiltPart? part, HashSet<string> claimed, HashSet<string> given, ExportedFolder exported)
    {
        foreach (var (path, file) in was?.Files ?? new Dictionary<string, LayerFile>())
        {
            var real = Path.Combine(folder, path);
            if (File.Exists(real) && !file.Is(real))
            {
                return new BuiltFileEdited(path);
            }
        }
        return part?.Files.Keys.FirstOrDefault(f => claimed.Contains(f) || (was?.Files.ContainsKey(f) != true && !given.Contains(f) && !exported.Wrote(f) && Path.Exists(Path.Combine(folder, f)))) is { } foreign
            ? new NotOurs(foreign)
            : null;
    }

    private void Finish(IReadOnlyDictionary<string, BuiltPart> parts)
    {
        BuiltRecord.Write(RecordPath, parts);
        File.Delete(JournalPath);
    }

    private BuiltState StateOf(BuiltPart part)
    {
        var state = BuiltState.Whole;
        foreach (var (path, file) in part.Files)
        {
            var real = Path.Combine(folder, path);
            if (!File.Exists(real))
            {
                state = BuiltState.Broken;
            }
            else if (!file.Is(real))
            {
                return BuiltState.Edited;
            }
        }
        return state;
    }

    private bool Holds(BuiltPart part) => part.Files.All(f => Same(f.Key, f.Value));

    // read whole, as two builds moments apart can agree in size and time
    private bool Same(string path, LayerFile file) =>
        new FileInfo(Path.Combine(folder, path)) is { Exists: true } real && real.Length == file.Size && LayerFile.HashOf(real.FullName) == file.Sha256;

    // and the folders it leaves empty
    private void Delete(string path)
    {
        var real = Path.Combine(folder, path);
        if (!File.Exists(real))
        {
            return;
        }
        File.Delete(real);
        DropEmptyAbove(path);
    }

    private void DropEmptyAbove(string path)
    {
        for (var above = Path.GetDirectoryName(path); !string.IsNullOrEmpty(above); above = Path.GetDirectoryName(above))
        {
            var empty = Path.Combine(folder, above);
            if (Directory.EnumerateFileSystemEntries(empty).Any())
            {
                return;
            }
            Directory.Delete(empty);
        }
    }
}
