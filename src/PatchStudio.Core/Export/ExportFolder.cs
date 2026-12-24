// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <summary>Loose files in a folder, with a Mod Organizer 2 <c>meta.ini</c> unless it already has one; nothing is written into a folder holding files
/// no export wrote, and no file an export did not write is replaced or removed.</summary>
/// <param name="Folder">Where the files go.</param>
public sealed record ExportFolder(string Folder) : ExportTarget
{
    internal override Problem? Refused() => ExportedMods.Foreign(Folder) ? new ForeignFolder(Folder) : null;

    internal override bool WantsMeta() => !File.Exists(Path.Combine(Folder, ModMeta.FileName));

    // the files the writers wrote and the layers hold over what earlier exports wrote, the rest refused; what is placed is listed even when placing fails
    internal override ExportResult Place(ExportResult result, OutputFiles output, Project project)
    {
        ExportedMods.Sweep(Folder);
        var earlier = ExportedFolder.Read(Folder);
        var refused = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var placed = new List<string>();
        List<Problem> lost = [];
        List<string> copied = [];
        // listed by the mod itself, not among what exports write
        var built = ExportRun.Written(result).Where(f => output.IsBuiltIn(f, Folder)).ToList();
        var mod = new BuiltMod(Folder);
        mod.Repair();
        // a hash is listed only for what lasts, as the next export leaves such a file as it is
        void List(bool complete)
        {
            Disk.Flush(copied);
            earlier.Record(project.Id, Listed(placed), complete);
        }
        IEnumerable<KeyValuePair<string, string?>> Listed(IEnumerable<string> files) =>
            files.Where(f => !ModMeta.Is(f)).Select(f => KeyValuePair.Create(f, output.Held(f)?.Sha256));
        try
        {
            var going = ExportRun.Written(result).Except(built, StringComparer.OrdinalIgnoreCase).ToList();
            var over = going.ToHashSet(StringComparer.OrdinalIgnoreCase);
            DisabledBuilds.PutAside(mod, project, over);
            mod.Remove(over.Contains);
            refused.UnionWith(going.Where(f => !Clear(earlier, f)));
            going.RemoveAll(refused.Contains);
            earlier.Expect(project.Id, Listed(going));
            foreach (var file in going)
            {
                var target = Path.Combine(Folder, file);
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
        if (outcome.Complete)
        {
            DisabledBuilds.PutAside(mod, project);
            mod.KeepOnly(built);
            DisabledBuilds.Tidy(mod, project);
        }
        return outcome;
    }

    // the path, and any file standing where a Folder above it goes; a file an export wrote there is left for the copy to replace
    private bool Clear(ExportedFolder earlier, string relative)
    {
        var parts = relative.Split('/');
        for (var i = 1; i < parts.Length; i++)
        {
            var above = string.Join('/', parts[..i]);
            if (File.Exists(Path.Combine(Folder, above)) && !earlier.ClearWay(above))
            {
                return false;
            }
        }
        return File.Exists(Path.Combine(Folder, relative)) ? earlier.Wrote(relative) : earlier.ClearWay(relative);
    }
}
