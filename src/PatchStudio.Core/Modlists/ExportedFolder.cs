// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Export;

namespace PatchStudio.Core.Modlists;

/// <summary>What the last export to a folder wrote, its marker read once, for the next to replace and remove.</summary>
public sealed partial class ExportedFolder
{
    private readonly string _folder;
    // by path, the content's SHA-256 for a file a layer held
    private readonly Dictionary<string, string?> _listed;

    private ExportedFolder(string folder, Dictionary<string, string?> listed) => (_folder, _listed) = (folder, listed);

    /// <param name="folder">The export's folder, marked or not.</param>
    public static ExportedFolder Read(string folder)
    {
        var marker = Path.Combine(folder, ExportedMods.Marker);
        Dictionary<string, string?> listed = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var line in File.Exists(marker) ? File.ReadLines(marker).Where(l => ProjectStamp.Read(l) is null) : [])
        {
            var hashed = Hashed().Match(line);
            var path = ExportedMods.Normal(hashed.Success ? line[..hashed.Index] : line);
            if (MemoryFiles.Inside(path))
            {
                listed[path] = hashed.Success ? hashed.Groups[1].Value : null;
            }
        }
        return new ExportedFolder(folder, listed);
    }

    /// <summary>The files, relative to the folder.</summary>
    public IReadOnlySet<string> Files => _listed.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether the last export wrote the file.</summary>
    /// <param name="relative">Relative to the folder.</param>
    public bool Wrote(string relative) => _listed.ContainsKey(ExportedMods.Normal(relative));

    /// <summary>The SHA-256 the file had as written; null when it is not known.</summary>
    /// <param name="relative">Relative to the folder.</param>
    public string? HashOf(string relative) => _listed.GetValueOrDefault(ExportedMods.Normal(relative));

    /// <summary>Removes a file or folder the last export wrote at the path, so a file can replace a folder or the reverse.</summary>
    /// <param name="relative">Relative to the folder.</param>
    /// <returns>False when something no export wrote is in the way.</returns>
    public bool ClearWay(string relative)
    {
        var path = Path.Combine(_folder, relative);
        if (File.Exists(path))
        {
            if (!Wrote(relative))
            {
                return false;
            }
            File.Delete(path);
        }
        else if (Directory.Exists(path))
        {
            if (!Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories).All(f => Wrote(Path.GetRelativePath(_folder, f))))
            {
                return false;
            }
            Directory.Delete(path, recursive: true);
        }
        return true;
    }

    /// <summary>Lists what an export is about to write along with what the last one wrote, so one stopped part way leaves only files the next knows
    /// as its own.</summary>
    /// <param name="project">The project exported.</param>
    /// <param name="files">As <see cref="Record"/> takes them.</param>
    public void Expect(Guid project, IEnumerable<KeyValuePair<string, string?>> files)
    {
        var expected = _listed.ToDictionary(StringComparer.OrdinalIgnoreCase);
        foreach (var (path, hash) in files)
        {
            expected[ExportedMods.Normal(path)] = HashOf(path) == hash ? hash : null;
        }
        Mark(project, expected);
    }

    /// <summary>Lists what an export wrote; when it is complete, deletes what the last export wrote and this one did not. A file
    /// written again under a name differing only in case leaves none under the old one.</summary>
    /// <param name="project">The project exported.</param>
    /// <param name="written">Paths relative to the folder, each with its content's SHA-256 when that is known.</param>
    /// <param name="complete">Every writer wrote; when one failed, its earlier files are kept and stay listed.</param>
    public void Record(Guid project, IEnumerable<KeyValuePair<string, string?>> written, bool complete)
    {
        Dictionary<string, string?> kept = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var (path, hash) in written)
        {
            kept[ExportedMods.Normal(path)] = hash;
        }
        var spelled = kept.Keys.ToHashSet(StringComparer.Ordinal);
        var tellsCase = TellsCase();
        foreach (var (earlier, hash) in _listed.Where(f => !spelled.Contains(f.Key)))
        {
            var path = Path.Combine(_folder, earlier);
            var renamed = kept.ContainsKey(earlier);
            if (!File.Exists(path) || (renamed && !tellsCase))
            {
                continue;
            }
            if (complete || renamed)
            {
                File.Delete(path);
            }
            else
            {
                kept[earlier] = hash;
            }
        }
        Mark(project, kept);
    }

    /// <summary>Takes files off the list, which stay where they are and are another's from now on.</summary>
    /// <param name="project">The project exported.</param>
    /// <param name="files">Relative to the folder.</param>
    public void Forget(Guid project, IEnumerable<string> files)
    {
        var forgotten = files.Count(f => _listed.Remove(ExportedMods.Normal(f)));
        if (forgotten > 0)
        {
            Mark(project, _listed);
        }
    }

    // whether names differing only in case are two files on the folder's drive
    private bool TellsCase() => ExportedMods.IsExport(_folder) && !File.Exists(Path.Combine(_folder, ExportedMods.Marker.ToUpperInvariant()));

    private void Mark(Guid project, IEnumerable<KeyValuePair<string, string?>> files)
    {
        Directory.CreateDirectory(_folder);
        ReplacedFile.Write(Path.Combine(_folder, ExportedMods.Marker), temporary =>
        {
            File.WriteAllLines(temporary, Marked(project, files));
            Disk.Flush([temporary]);
            return null;
        });
    }

    /// <summary>A marker's lines: the project, then each file.</summary>
    /// <param name="project">The project exported.</param>
    /// <param name="files">As <see cref="Record"/> takes them, with forward slashes.</param>
    internal static IEnumerable<string> Marked(Guid project, IEnumerable<KeyValuePair<string, string?>> files) =>
        files.OrderBy(f => f.Key, StringComparer.OrdinalIgnoreCase).Select(f => f.Value is { } hash ? $"{f.Key}\t{hash}" : f.Key).Prepend(ProjectStamp.Description(project));

    // a path with a tab of its own is not mistaken for one with a hash
    [GeneratedRegex("\t([0-9a-f]{64})$")]
    private static partial Regex Hashed();
}
