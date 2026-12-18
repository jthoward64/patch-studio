// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Export;

/// <summary>Loose files in a folder, with a Mod Organizer 2 <c>meta.ini</c> unless it already has one; nothing is written into a folder holding files
/// no export wrote, and no file an export did not write is replaced or removed.</summary>
/// <param name="Folder">Where the files go.</param>
public sealed record ExportFolder(string Folder) : ExportTarget
{
    internal override Problem? Refused() => ExportedMods.Foreign(Folder) ? new ForeignFolder(Folder) : null;

    internal override bool WantsMeta() => !File.Exists(Path.Combine(Folder, ModMeta.FileName));

    // the files the writers wrote over what earlier exports wrote, the rest refused; what is placed is listed even when placing fails
    internal override ExportResult Place(ExportResult result, MemoryFiles output)
    {
        ExportedMods.Sweep(Folder);
        var refused = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var placed = new List<string>();
        try
        {
            foreach (var file in ExportRun.Written(result))
            {
                if (!Clear(file))
                {
                    refused.Add(file);
                    continue;
                }
                var target = Path.Combine(Folder, file);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                var content = output.Read(file) ?? throw new FileNotFoundException("A writer reported the file written but did not write it", file);
                ReplacedFile.Write(target, stream => stream.Write(content));
                placed.Add(file);
            }
        }
        catch
        {
            ExportedMods.Record(Folder, Listed(placed), complete: false);
            throw;
        }
        var outcome = result with
        {
            Files = placed,
            Problems = [.. result.Problems, .. refused.Order(StringComparer.OrdinalIgnoreCase).Select(f => new NotOurs(f))],
            Complete = result.Complete && refused.Count == 0,
        };
        ExportedMods.Record(Folder, Listed(outcome.Files), outcome.Complete);
        return outcome;
    }

    // a mod manager edits the meta.ini once it is there, so no export lists it to replace or remove
    private static IEnumerable<string> Listed(IEnumerable<string> placed) => placed.Where(f => !ModMeta.Is(f));

    // the path, and any file standing where a folder above it goes; a file an export wrote there is left for the copy to replace
    private bool Clear(string relative)
    {
        var parts = relative.Split('/');
        for (var i = 1; i < parts.Length; i++)
        {
            var above = string.Join('/', parts[..i]);
            if (File.Exists(Path.Combine(Folder, above)) && !ExportedMods.ClearWay(Folder, above))
            {
                return false;
            }
        }
        return File.Exists(Path.Combine(Folder, relative)) ? ExportedMods.Wrote(Folder, relative) : ExportedMods.ClearWay(Folder, relative);
    }
}
