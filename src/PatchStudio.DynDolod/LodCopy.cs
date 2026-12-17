// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.DynDolod;

/// <summary>A copy of a program's folder to run, as it writes beside itself.</summary>
internal sealed class LodCopy
{
    private readonly string[] _outputs;

    /// <param name="from">The program's folder.</param>
    /// <param name="parts">Its files, by their path in it.</param>
    /// <param name="folder">The copy, which is kept; files changed since in either are copied again.</param>
    /// <param name="stays">A folder in the copy whose files are the program's own between runs; null for none.</param>
    /// <param name="outputs">The folders in the copy it writes what it makes into.</param>
    /// <param name="cancel">Stops it.</param>
    public LodCopy(string from, IEnumerable<string> parts, string folder, string? stays, string[] outputs, CancellationToken cancel)
    {
        (Folder, _outputs) = (Directory.CreateDirectory(folder).FullName, outputs);
        Clear();
        Remove("Logs");
        var files = parts.ToHashSet(StringComparer.Ordinal);
        var kept = stays is null ? null : Path.Combine(Folder, stays) + Path.DirectorySeparatorChar;
        foreach (var old in Directory.EnumerateFiles(Folder, "*", SearchOption.AllDirectories)
            .Where(f => !files.Contains(Path.GetRelativePath(Folder, f)) && !(kept is not null && f.StartsWith(kept, StringComparison.Ordinal))).ToList())
        {
            File.Delete(old);
        }
        foreach (var file in files)
        {
            cancel.ThrowIfCancellationRequested();
            var (original, copy) = (new FileInfo(Path.Combine(from, file)), new FileInfo(Path.Combine(Folder, file)));
            if (!copy.Exists || copy.Length != original.Length || copy.LastWriteTimeUtc != original.LastWriteTimeUtc)
            {
                copy.Directory!.Create();
                original.CopyTo(copy.FullName, overwrite: true);
            }
        }
    }

    public string Folder { get; }

    /// <summary>Removes what a run made; its logs stay until the next.</summary>
    public void Clear()
    {
        foreach (var output in _outputs)
        {
            Remove(output);
        }
    }

    private void Remove(string name)
    {
        var folder = Path.Combine(Folder, name);
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
