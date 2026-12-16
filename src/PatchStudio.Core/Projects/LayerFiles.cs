// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>Files a generated layer holds besides records, kept in a folder laid out like the data folder.</summary>
public static class LayerFiles
{
    /// <summary>Writes each file under its data path into the folder; a path leading out of the folder is left out.</summary>
    /// <returns>The paths written.</returns>
    public static IReadOnlyList<string> Write(IReadOnlyDictionary<string, byte[]> files, string folder)
    {
        ArgumentNullException.ThrowIfNull(files);
        var root = Path.GetFullPath(folder);
        List<string> written = [];
        foreach (var (path, bytes) in files)
        {
            var target = Path.GetFullPath(Path.Combine(root, path.Replace('\\', '/')));
            if (!target.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                continue;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, bytes);
            written.Add(path);
        }
        return written;
    }

    /// <summary>The files under the folder by their path in it, with forward slashes; none when it does not exist.</summary>
    public static IReadOnlyDictionary<string, byte[]> Read(string folder) =>
        (Directory.Exists(folder) ? Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories) : [])
            .ToDictionary(f => Path.GetRelativePath(folder, f).Replace('\\', '/'), File.ReadAllBytes, StringComparer.OrdinalIgnoreCase);
}
