// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.DynDolod;

/// <summary>A copy of DynDOLOD's folder to run, as it writes beside itself and takes only some folders for its output.</summary>
internal sealed class LodCopy
{
    /// <param name="program">DynDOLOD.</param>
    /// <param name="folder">The copy, which is kept; files changed since in either are copied again.</param>
    /// <param name="cancel">Stops it.</param>
    public LodCopy(LodProgram program, string folder, CancellationToken cancel)
    {
        Folder = Directory.CreateDirectory(folder).FullName;
        Clear();
        Remove("Logs");
        var files = program.Files().ToHashSet(StringComparer.Ordinal);
        var cache = Path.Combine(LodFolders.Settings(Folder), "Cache") + Path.DirectorySeparatorChar;
        foreach (var old in Directory.EnumerateFiles(Folder, "*", SearchOption.AllDirectories).Where(f => !files.Contains(Path.GetRelativePath(Folder, f)) && !f.StartsWith(cache, StringComparison.Ordinal)).ToList())
        {
            File.Delete(old);
        }
        foreach (var file in files)
        {
            cancel.ThrowIfCancellationRequested();
            var (from, to) = (new FileInfo(Path.Combine(program.Folder, file)), new FileInfo(Path.Combine(Folder, file)));
            if (!to.Exists || to.Length != from.Length || to.LastWriteTimeUtc != from.LastWriteTimeUtc)
            {
                to.Directory!.Create();
                from.CopyTo(to.FullName, overwrite: true);
            }
        }
    }

    public string Folder { get; }

    public string TexGenOutput => Path.Combine(Folder, LodFolders.TexGenOutput);

    public string Output => Path.Combine(Folder, LodFolders.Output);

    /// <summary>Removes what a run made; its logs stay until the next.</summary>
    public void Clear()
    {
        foreach (var output in LodFolders.Outputs)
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
