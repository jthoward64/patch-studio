// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Export;

/// <summary>What an export would write, without writing it anywhere or keeping the places it gives forms.</summary>
public static class ExportPreview
{
    private const int MaxText = 512 * 1024;

    /// <summary>Works out the export; the files layers hold are read only once their text is asked for.</summary>
    /// <returns>The files in path order, and what the export reported.</returns>
    /// <param name="session">The project.</param>
    /// <param name="format">How the Plugin target is written.</param>
    /// <param name="layout">As <see cref="ExportRun.Write"/> takes it.</param>
    public static (IReadOnlyList<OutputFile> Files, ExportResult Result) Of(ProjectSession session, ExportFormat format, PluginLayout? layout = null)
    {
        var (result, output) = ExportRun.Gathered(session, format, layout, meta: true);
        IReadOnlyList<OutputFile> files =
        [
            .. result.Files.Order(StringComparer.OrdinalIgnoreCase).Select(path =>
            {
                return new OutputFile(path, output.Size(path), () => IsText(path) ? Text(output, path) : null);
            }),
        ];
        return (files, result);
    }

    private static bool IsText(string path) =>
        Path.GetExtension(path).ToUpperInvariant() is ".INI" or ".TXT" or ".JSON" or ".YAML" or ".YML" or ".XML" or ".CSV";

    // the first part of a long file, as UTF-8 with or without a byte order mark
    private static string? Text(OutputFiles output, string path)
    {
        if (!output.Open(path).TryGet(out var content, out _))
        {
            return null;
        }
        using (content)
        {
            var bytes = new byte[Math.Min(content.Length, MaxText + 1)];
            content.ReadExactly(bytes);
            var length = Math.Min(bytes.Length, MaxText);
            // back to the start of a character the cut would split
            while (length < bytes.Length && length > 0 && (bytes[length] & 0xC0) == 0x80)
            {
                length--;
            }
            var text = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetString(bytes, 0, length).TrimStart('\uFEFF');
            return length == bytes.Length ? text : text + "\n…";
        }
    }
}
