// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>Files a generated layer holds besides records, kept in a folder laid out like the data folder.</summary>
public static class LayerFiles
{
    /// <summary>Writes each file under its data path; a path leading out of the data folder is left out.</summary>
    /// <returns>The paths written.</returns>
    public static IReadOnlyList<string> Write(IReadOnlyDictionary<string, byte[]> files, Contract.IWrittenFiles output)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(output);
        List<string> written = [];
        foreach (var (path, bytes) in files.Where(f => Export.MemoryFiles.Inside(f.Key)))
        {
            output.Write(path, bytes);
            written.Add(path);
        }
        return written;
    }

    /// <summary>Writes each file under its data path into the folder; a path leading out of the folder is left out.</summary>
    public static void Write(IReadOnlyDictionary<string, byte[]> files, string folder)
    {
        ArgumentNullException.ThrowIfNull(files);
        foreach (var (path, bytes) in files.Where(f => Export.MemoryFiles.Inside(f.Key)))
        {
            var target = Path.Combine(folder, path.Replace('\\', '/'));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, bytes);
        }
    }

    /// <summary>The files under the folder by their path in it, with forward slashes; none when it does not exist.</summary>
    public static IReadOnlyDictionary<string, byte[]> Read(string folder) =>
        (Directory.Exists(folder) ? Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories) : [])
            .ToDictionary(f => Path.GetRelativePath(folder, f).Replace('\\', '/'), File.ReadAllBytes, StringComparer.OrdinalIgnoreCase);
}
