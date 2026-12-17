// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Export;

/// <summary>Exports a project to a folder or a <c>.zip</c>, with a Mod Organizer 2 <c>meta.ini</c> unless the folder already has one.</summary>
public static class ExportRun
{
    /// <param name="session">The project.</param>
    /// <param name="format">How the Plugin target is written.</param>
    /// <param name="folder">Where the files, or the archive, go.</param>
    /// <param name="name">The archive's name.</param>
    /// <param name="zip">Whether to write one <c>.zip</c> laid out like the data folder instead of loose files.</param>
    /// <param name="layout">How the Plugin target lays its records out; null for one full plugin.</param>
    /// <returns>
    /// Paths relative to <paramref name="folder"/>, and what was not written; nothing is written into a folder holding files no export wrote, and
    /// no file an export did not write is replaced or removed. The places written plugins give the project's own forms are kept.
    /// </returns>
    public static ExportResult Write(ProjectSession session, ExportFormat format, string folder, string name, bool zip, PluginLayout? layout = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        var result = Unkept(session, format, folder, name, zip, layout);
        if (result.Files.Count > 0)
        {
            session.Keep(result.Placed);
        }
        return result;
    }

    /// <summary>As <see cref="Write"/>, keeping none of the places it gives forms.</summary>
    internal static ExportResult Unkept(ProjectSession session, ExportFormat format, string folder, string name, bool zip, PluginLayout? layout)
    {
        if (!zip && ExportedMods.Foreign(folder))
        {
            return new ExportResult([], [new ForeignFolder(folder)], Complete: false);
        }
        ExportedMods.Sweep(folder);
        var (result, output) = InMemory(session, format, layout, meta: zip || !File.Exists(Path.Combine(folder, ModMeta.FileName)));
        return zip ? Zipped(result, output, folder, name) : Placed(result, output, folder);
    }

    /// <summary>What the export writes, written into memory, keeping none of the places it gives forms.</summary>
    /// <param name="session">The project.</param>
    /// <param name="format">How the Plugin target is written.</param>
    /// <param name="layout">As <see cref="Write"/> takes it.</param>
    /// <param name="meta">Whether a <c>meta.ini</c> goes with the files.</param>
    internal static (ExportResult Result, MemoryFiles Files) InMemory(ProjectSession session, ExportFormat format, PluginLayout? layout, bool meta)
    {
        var output = new MemoryFiles();
        var result = session.Export(format, output, layout);
        if (result.Files.Count > 0 && meta)
        {
            ModMeta.Write(output, session.Modlist.Release, DateOnly.FromDateTime(DateTime.Now));
            result = result with { Files = [.. result.Files, ModMeta.FileName] };
        }
        return (result, output);
    }

    // the files the writers wrote over what earlier exports wrote, the rest refused; what is placed is listed even when placing fails
    private static ExportResult Placed(ExportResult result, MemoryFiles output, string folder)
    {
        var refused = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var placed = new List<string>();
        try
        {
            foreach (var file in Written(result))
            {
                if (!Clear(folder, file))
                {
                    refused.Add(file);
                    continue;
                }
                var target = Path.Combine(folder, file);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                var content = output.Read(file) ?? throw new FileNotFoundException("A writer reported the file written but did not write it", file);
                ReplacedFile.Write(target, stream => stream.Write(content));
                placed.Add(file);
            }
        }
        catch
        {
            ExportedMods.Record(folder, Listed(placed), complete: false);
            throw;
        }
        var outcome = result with
        {
            Files = placed,
            Problems = [.. result.Problems, .. refused.Order(StringComparer.OrdinalIgnoreCase).Select(f => new NotOurs(f))],
            Complete = result.Complete && refused.Count == 0,
        };
        ExportedMods.Record(folder, Listed(outcome.Files), outcome.Complete);
        return outcome;
    }

    // a mod manager edits the meta.ini once it is there, so no export lists it to replace or remove
    private static IEnumerable<string> Listed(IEnumerable<string> placed) => placed.Where(f => !ModMeta.Is(f));

    // what the writers say they wrote, never what a failed one left behind
    private static IEnumerable<string> Written(ExportResult result) => result.Files.Select(Slashed).Distinct(StringComparer.OrdinalIgnoreCase);

    // the path, and any file standing where a folder above it goes; a file an export wrote there is left for the copy to replace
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
        return File.Exists(Path.Combine(folder, relative)) ? ExportedMods.Wrote(folder, relative) : ExportedMods.ClearWay(folder, relative);
    }

    // listed beside what earlier exports to the folder wrote, which stays; the last archive stays until the new one is whole
    private static ExportResult Zipped(ExportResult result, MemoryFiles output, string folder, string name)
    {
        var archive = FileNames.Safe(name) + ".zip";
        if (!Clear(folder, archive))
        {
            return result with { Files = [], Problems = [.. result.Problems, new NotOurs(archive)], Complete = false };
        }
        Directory.CreateDirectory(folder);
        try
        {
            ReplacedFile.Write(Path.Combine(folder, archive), stream =>
            {
                using var zipped = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
                foreach (var file in Written(result))
                {
                    using var entry = zipped.CreateEntry(file).Open();
                    entry.Write(output.Read(file) ?? throw new FileNotFoundException("A writer reported the file written but did not write it", file));
                }
            });
        }
        finally
        {
            ExportedMods.Record(folder, [archive], complete: false);
        }
        return result with { Files = [archive] };
    }

    private static string Slashed(string path) => path.Replace('\\', '/');

    /// <summary>Lists the files a folder export wrote, so the next export to that folder removes those it no longer writes.</summary>
    public const string Manifest = ExportedMods.Marker;
}
