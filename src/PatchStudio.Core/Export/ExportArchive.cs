// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using System.Text;
using PatchStudio.Contract;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <summary>One <c>.zip</c> laid out like the data folder, with a Mod Organizer 2 <c>meta.ini</c>, replacing whatever file is at its path; the last
/// archive stays until the new one is whole, and when the export is incomplete.</summary>
/// <param name="Archive">The archive's full path.</param>
public sealed record ExportArchive(string Archive) : ExportTarget
{
    internal override Problem? Refused() => null;

    internal override bool WantsMeta() => true;

    internal override ExportResult Place(ExportResult result, OutputFiles output, Project project)
    {
        var replaces = File.Exists(Archive);
        if (replaces && !result.Complete)
        {
            return result with { Files = [] };
        }
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(Archive))!);
        List<Problem> lost = [];
        var kept = ReplacedFile.Write(Archive, temporary =>
        {
            using var zipped = ZipFile.Open(temporary, ZipArchiveMode.Create);
            var packed = new List<KeyValuePair<string, string?>>();
            foreach (var file in ExportRun.Written(result))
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
                using var marker = new MemoryStream(Encoding.UTF8.GetBytes(string.Join('\n', ExportedFolder.Marked(project.Id, packed)) + "\n"));
                zipped.Add(ExportedMods.Marker, marker, null);
            }
            return replaces ? lost.FirstOrDefault() : null;
        }) is not null;
        return result with { Files = kept ? [] : [Path.GetFileName(Archive)], Problems = [.. result.Problems, .. lost], Complete = result.Complete && lost.Count == 0 };
    }
}
