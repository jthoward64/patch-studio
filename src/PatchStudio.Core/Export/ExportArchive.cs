// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using PatchStudio.Contract;

namespace PatchStudio.Core.Export;

/// <summary>One <c>.zip</c> laid out like the data folder, with a Mod Organizer 2 <c>meta.ini</c>, replacing whatever file is at its path; the last
/// archive stays until the new one is whole.</summary>
/// <param name="Archive">The archive's full path.</param>
public sealed record ExportArchive(string Archive) : ExportTarget
{
    internal override Problem? Refused() => null;

    internal override bool WantsMeta() => true;

    internal override ExportResult Place(ExportResult result, MemoryFiles output)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(Archive))!);
        ReplacedFile.Write(Archive, stream =>
        {
            using var zipped = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
            foreach (var file in ExportRun.Written(result))
            {
                using var entry = zipped.CreateEntry(file).Open();
                entry.Write(output.Read(file) ?? throw new FileNotFoundException("A writer reported the file written but did not write it", file));
            }
        });
        return result with { Files = [Path.GetFileName(Archive)] };
    }
}
