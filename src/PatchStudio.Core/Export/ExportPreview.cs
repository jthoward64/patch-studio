// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Export;

/// <summary>What an export would write, without writing it anywhere the user keeps files.</summary>
public static class ExportPreview
{
    private const int MaxText = 512 * 1024;

    /// <summary>Exports into a temporary folder, reads back what was written, and removes the folder.</summary>
    /// <returns>The files in path order, and what the export reported.</returns>
    /// <param name="session">The project.</param>
    /// <param name="format">What to write.</param>
    /// <param name="name">Base name for the plugin.</param>
    /// <param name="switchOff">As <see cref="ExportRun.Write"/> takes it.</param>
    /// <param name="loadLast">As <see cref="Exporter.Export"/> takes it.</param>
    /// <param name="layout">As <see cref="ExportRun.Write"/> takes it.</param>
    public static (IReadOnlyList<OutputFile> Files, ExportResult Result) Of(ProjectSession session, ExportFormat format, string name, bool switchOff = false, bool loadLast = false, PluginLayout? layout = null)
    {
        var folder = Directory.CreateTempSubdirectory("patchstudio-preview-").FullName;
        try
        {
            var result = ExportRun.Write(session, format, folder, name, zip: false, switchOff, loadLast, layout);
            IReadOnlyList<OutputFile> files =
            [
                .. result.Files.Order(StringComparer.OrdinalIgnoreCase).Select(path =>
                {
                    var full = Path.Combine(folder, path);
                    var size = new FileInfo(full).Length;
                    return new OutputFile(path, size, IsText(path) ? Read(full, size) : null);
                }),
            ];
            return (files, result);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static bool IsText(string path) =>
        Path.GetExtension(path).ToUpperInvariant() is ".INI" or ".TXT" or ".JSON" or ".YAML" or ".YML" or ".XML" or ".CSV";

    private static string Read(string path, long size)
    {
        if (size <= MaxText)
        {
            return File.ReadAllText(path);
        }
        using var reader = new StreamReader(path);
        var buffer = new char[MaxText];
        var read = reader.ReadBlock(buffer, 0, MaxText);
        return new string(buffer, 0, read) + "\n…";
    }
}
