// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using System.Text;
using PatchStudio.Contract;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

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
        using var held = LayerHolds.Of(session.Project);
        var (result, output) = Gathered(session, format, layout, meta: zip || !File.Exists(Path.Combine(folder, ModMeta.FileName)));
        return zip ? Zipped(result, output, folder, name, session.Project.Id) : Placed(result, output, folder, session.Project.Id);
    }

    /// <summary>What the export writes, written nowhere, keeping none of the places it gives forms.</summary>
    /// <param name="session">The project.</param>
    /// <param name="format">How the Plugin target is written.</param>
    /// <param name="layout">As <see cref="Write"/> takes it.</param>
    /// <param name="meta">Whether a <c>meta.ini</c> goes with the files.</param>
    internal static (ExportResult Result, OutputFiles Files) Gathered(ProjectSession session, ExportFormat format, PluginLayout? layout, bool meta)
    {
        var output = new OutputFiles();
        var result = session.Export(format, output, layout);
        if (result.Files.Count > 0 && meta)
        {
            ModMeta.Write(output, session.Modlist.Release, DateOnly.FromDateTime(DateTime.Now));
            result = result with { Files = [.. result.Files, ModMeta.FileName] };
        }
        return (result, output);
    }

    // the files the writers wrote and the layers hold over what earlier exports wrote, the rest refused; what is placed is listed even when placing fails
    private static ExportResult Placed(ExportResult result, OutputFiles output, string folder, Guid project)
    {
        var earlier = ExportedFolder.Read(folder);
        var refused = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var placed = new List<string>();
        List<Problem> lost = [];
        List<string> copied = [];
        // listed by the mod itself, not among what exports write
        var built = Written(result).Where(f => output.IsBuiltIn(f, folder)).ToList();
        new BuiltMod(folder).KeepOnly(built);
        // a hash is listed only for what lasts, as the next export leaves such a file as it is
        void List(bool complete)
        {
            Disk.Flush(copied);
            earlier.Record(project, placed.Where(f => !ModMeta.Is(f)).Select(f => KeyValuePair.Create(f, output.Held(f)?.Sha256)), complete);
        }
        try
        {
            foreach (var file in Written(result).Except(built, StringComparer.OrdinalIgnoreCase))
            {
                if (!Clear(earlier, folder, file))
                {
                    refused.Add(file);
                    continue;
                }
                var target = Path.Combine(folder, file);
                if (output.Held(file) is { } held && earlier.HashOf(file) == held.Sha256 && held.Stamps(new FileInfo(target)))
                {
                    placed.Add(file);
                    continue;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                if (ReplacedFile.Write(target, temporary => output.CopyTo(file, temporary)) is { } problem)
                {
                    lost.Add(problem);
                    continue;
                }
                placed.Add(file);
                if (output.Held(file) is not null)
                {
                    copied.Add(target);
                }
            }
        }
        catch
        {
            List(complete: false);
            throw;
        }
        var outcome = result with
        {
            Files = [.. placed, .. built],
            Problems = [.. result.Problems, .. lost, .. refused.Order(StringComparer.OrdinalIgnoreCase).Select(f => new NotOurs(f))],
            Complete = result.Complete && refused.Count == 0 && lost.Count == 0,
        };
        List(outcome.Complete);
        return outcome;
    }

    // what the writers say they wrote, never what a failed one left behind
    private static IEnumerable<string> Written(ExportResult result) => result.Files.Select(Slashed).Distinct(StringComparer.OrdinalIgnoreCase);

    // the path, and any file standing where a folder above it goes; a file an export wrote there is left for the copy to replace
    private static bool Clear(ExportedFolder earlier, string folder, string relative)
    {
        var parts = relative.Split('/');
        for (var i = 1; i < parts.Length; i++)
        {
            var above = string.Join('/', parts[..i]);
            if (File.Exists(Path.Combine(folder, above)) && !earlier.ClearWay(above))
            {
                return false;
            }
        }
        return File.Exists(Path.Combine(folder, relative)) ? earlier.Wrote(relative) : earlier.ClearWay(relative);
    }

    // listed beside what earlier exports to the folder wrote, which stays; the last archive stays until the new one is whole
    private static ExportResult Zipped(ExportResult result, OutputFiles output, string folder, string name, Guid project)
    {
        var earlier = ExportedFolder.Read(folder);
        var archive = FileNames.Safe(name) + ".zip";
        if (!Clear(earlier, folder, archive))
        {
            return result with { Files = [], Problems = [.. result.Problems, new NotOurs(archive)], Complete = false };
        }
        Directory.CreateDirectory(folder);
        List<Problem> lost = [];
        try
        {
            ReplacedFile.Write(Path.Combine(folder, archive), temporary =>
            {
                using var zipped = ZipFile.Open(temporary, ZipArchiveMode.Create);
                var packed = new List<KeyValuePair<string, string?>>();
                foreach (var file in Written(result))
                {
                    if (!output.Open(file).TryGet(out var content, out var problem))
                    {
                        lost.Add(problem);
                        continue;
                    }
                    using (content)
                    {
                        zipped.Add(file, content, output.Held(file)?.Written);
                    }
                    if (!ModMeta.Is(file))
                    {
                        packed.Add(KeyValuePair.Create(file, output.Held(file)?.Sha256));
                    }
                }
                if (packed.Count > 0)
                {
                    using var marker = new MemoryStream(Encoding.UTF8.GetBytes(string.Join('\n', ExportedFolder.Marked(project, packed)) + "\n"));
                    zipped.Add(ExportedMods.Marker, marker, null);
                }
                return null;
            });
        }
        finally
        {
            earlier.Record(project, [KeyValuePair.Create(archive, (string?)null)], complete: false);
        }
        return result with { Files = [archive], Problems = [.. result.Problems, .. lost], Complete = result.Complete && lost.Count == 0 };
    }

    private static string Slashed(string path) => path.Replace('\\', '/');

    /// <summary>Lists the files a folder export wrote, so the next export to that folder removes those it no longer writes.</summary>
    public const string Manifest = ExportedMods.Marker;
}
