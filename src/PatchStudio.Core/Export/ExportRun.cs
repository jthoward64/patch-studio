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
    /// <returns>
    /// Paths relative to <paramref name="folder"/>, and what was not written; nothing is written into a folder holding files no export wrote, and
    /// no file an export did not write is replaced or removed.
    /// </returns>
    public static ExportResult Write(ProjectSession session, ExportFormat format, string folder, string name, bool zip, bool switchOff = false)
    {
        if (!zip && ExportedMods.Foreign(folder))
        {
            return new ExportResult([], [new ForeignFolder(folder)], Complete: false);
        }
        var staging = Directory.CreateTempSubdirectory("patchstudio-export-").FullName;
        try
        {
            var result = session.Export(format, staging, name);
            if (switchOff)
            {
                result = result with { Files = [.. result.Files, .. Blank(session.TakenIn, staging, result.Files)] };
            }
            return zip ? Zipped(result, staging, folder, name) : Placed(result, staging, folder);
        }
        finally
        {
            Directory.Delete(staging, recursive: true);
        }
    }

    // the staged files over what earlier exports wrote, the rest refused
    private static ExportResult Placed(ExportResult result, string staging, string folder)
    {
        var refused = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var source in Directory.EnumerateFiles(staging, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var relative = Slashed(Path.GetRelativePath(staging, source));
            if (!Clear(folder, relative))
            {
                refused.Add(relative);
                continue;
            }
            var target = Path.Combine(folder, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(source, target, overwrite: true);
        }
        var placed = result with
        {
            Files = [.. result.Files.Where(f => !refused.Contains(Slashed(f)))],
            Problems = [.. result.Problems, .. refused.Order(StringComparer.OrdinalIgnoreCase).Select(f => new NotOurs(f))],
            Complete = result.Complete && refused.Count == 0,
        };
        ExportedMods.Record(folder, placed.Files, placed.Complete);
        return placed;
    }

    // the path, and any file standing where a folder above it goes
    private static bool Clear(string folder, string relative)
    {
        var parts = relative.Split('/');
        for (var i = 1; i < parts.Length; i++)
        {
            var above = string.Join('/', parts[..i]);
            if (File.Exists(Path.Combine(folder, above)) && !ExportedMods.ClearWay(folder, above))
            {
                return false;
            }
        }
        return ExportedMods.ClearWay(folder, relative);
    }

    // listed beside what earlier exports to the folder wrote, which stays
    private static ExportResult Zipped(ExportResult result, string staging, string folder, string name)
    {
        var archive = name + ".zip";
        if (!ExportedMods.ClearWay(folder, archive))
        {
            return result with { Files = [], Problems = [.. result.Problems, new NotOurs(archive)], Complete = false };
        }
        Directory.CreateDirectory(folder);
        ZipFile.CreateFromDirectory(staging, Path.Combine(folder, archive));
        ExportedMods.Record(folder, [archive], complete: false);
        return result with { Files = [archive] };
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
