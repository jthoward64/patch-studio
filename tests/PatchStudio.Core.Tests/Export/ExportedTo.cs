// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

/// <summary>An export written into memory, then into a folder for a test to read back.</summary>
internal static class ExportedTo
{
    public static ExportResult Folder(
        ExportPlan plan, IReadOnlyDictionary<FormKey, IRecordContext> records, IModlistContext modlist, string folder, Func<IWriter, string> nameOf)
    {
        var output = new MemoryFiles();
        var result = Exporter.Export(plan, records, modlist, output, nameOf);
        foreach (var (path, content) in output.Files)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, path))!);
            File.WriteAllBytes(Path.Combine(folder, path), content);
        }
        return result;
    }

    public static ExportResult Folder(ProjectSession session, ExportFormat format, string folder)
    {
        var output = new OutputFiles();
        var result = session.Export(format, output);
        foreach (var path in output.Paths)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, path))!);
            output.CopyTo(path, Path.Combine(folder, path)).ShouldBeNull();
        }
        return result;
    }
}
