// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Tests.Export;

/// <summary>An export written into memory, then into a folder for a test to read back.</summary>
internal static class ExportedTo
{
    public static ExportResult Folder(
        ExportPlan plan, IReadOnlyDictionary<FormKey, IRecordContext> records, IModlistContext modlist, string folder, Func<IWriter, string> nameOf)
    {
        var output = new MemoryFiles();
        var result = Exporter.Export(plan, records, modlist, output, nameOf);
        LayerFiles.Write(output.Files, folder);
        return result;
    }

    public static ExportResult Folder(ProjectSession session, ExportFormat format, string folder)
    {
        var output = new MemoryFiles();
        var result = session.Export(format, output);
        LayerFiles.Write(output.Files, folder);
        return result;
    }
}
