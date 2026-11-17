// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Export;

/// <summary>Exports one or more presets to a folder or a <c>.zip</c>.</summary>
public static class ExportRun
{
    /// <param name="session">The project.</param>
    /// <param name="presets">The presets; with several, each writes to a folder named after it.</param>
    /// <param name="folder">Where the files, or the archive, go.</param>
    /// <param name="name">Base name for the files written, and the archive's name.</param>
    /// <param name="zip">Whether to write one <c>.zip</c> laid out like the data folder instead of loose files.</param>
    /// <returns>Paths relative to <paramref name="folder"/>, and what was not written.</returns>
    public static ExportResult Write(ProjectSession session, IReadOnlyList<ExportPreset> presets, string folder, string name, bool zip)
    {
        var staging = zip ? Directory.CreateTempSubdirectory("patchstudio-export-").FullName : folder;
        try
        {
            var files = new List<string>();
            var problems = new List<string>();
            foreach (var preset in presets)
            {
                var sub = presets.Count > 1 ? SafeFolder(preset.Name) : "";
                var result = session.Export(preset, Path.Combine(staging, sub), name);
                files.AddRange(result.Files.Select(f => Path.Combine(sub, f)));
                problems.AddRange(result.Problems.Select(p => presets.Count > 1 ? $"{preset.Name}: {p}" : p));
            }
            if (!zip)
            {
                return new ExportResult(files, problems);
            }
            Directory.CreateDirectory(folder);
            var archive = name + ".zip";
            File.Delete(Path.Combine(folder, archive));
            ZipFile.CreateFromDirectory(staging, Path.Combine(folder, archive));
            return new ExportResult([archive], problems);
        }
        finally
        {
            if (zip)
            {
                Directory.Delete(staging, recursive: true);
            }
        }
    }

    private static string SafeFolder(string name) => string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
}
