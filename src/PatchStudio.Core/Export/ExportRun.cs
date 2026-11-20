// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Export;

/// <summary>Exports a project to a folder or a <c>.zip</c>.</summary>
public static class ExportRun
{
    /// <param name="session">The project.</param>
    /// <param name="format">What to write.</param>
    /// <param name="folder">Where the files, or the archive, go.</param>
    /// <param name="name">Base name for the plugin, and the archive's name.</param>
    /// <param name="zip">Whether to write one <c>.zip</c> laid out like the data folder instead of loose files.</param>
    /// <param name="switchOff">
    /// Whether to write an empty file in place of each rule file the project took in, so a mod manager laying the export over the mods they came from leaves
    /// their frameworks nothing to read; a path the export writes itself is left as written.
    /// </param>
    /// <returns>Paths relative to <paramref name="folder"/>, and what was not written; nothing is written into a folder holding files no export wrote.</returns>
    public static ExportResult Write(ProjectSession session, ExportFormat format, string folder, string name, bool zip, bool switchOff = false)
    {
        if (!zip && ExportedMods.Foreign(folder))
        {
            return new ExportResult([], [new ForeignFolder(folder)], Complete: false);
        }
        var staging = zip ? Directory.CreateTempSubdirectory("patchstudio-export-").FullName : folder;
        try
        {
            var result = session.Export(format, staging, name);
            if (switchOff)
            {
                result = result with { Files = [.. result.Files, .. Blank(session.TakenIn, staging, result.Files)] };
            }
            if (!zip)
            {
                ExportedMods.Record(folder, result.Files, result.Complete);
                return result;
            }
            Directory.CreateDirectory(folder);
            var archive = name + ".zip";
            File.Delete(Path.Combine(folder, archive));
            ZipFile.CreateFromDirectory(staging, Path.Combine(folder, archive));
            return result with { Files = [archive] };
        }
        finally
        {
            if (zip)
            {
                Directory.Delete(staging, recursive: true);
            }
        }
    }

    private static List<string> Blank(IEnumerable<string> files, string folder, IReadOnlyList<string> written)
    {
        var taken = new HashSet<string>(written.Select(Slashed), StringComparer.OrdinalIgnoreCase);
        var blanked = new List<string>();
        foreach (var file in files.Select(Slashed).Where(ExportedMods.Inside).Order(StringComparer.OrdinalIgnoreCase).Where(taken.Add))
        {
            var path = Path.Combine(folder, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, []);
            blanked.Add(file);
        }
        return blanked;
    }

    private static string Slashed(string path) => path.Replace('\\', '/');

    /// <summary>Lists the files a folder export wrote, so the next export to that folder removes those it no longer writes.</summary>
    public const string Manifest = ExportedMods.Marker;
}
