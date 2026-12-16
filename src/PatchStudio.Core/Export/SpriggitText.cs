// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;

namespace PatchStudio.Core.Export;

/// <summary>The Plugin target's plugins as Spriggit text, converted by the user's Spriggit command line tool.</summary>
public static class SpriggitText
{
    /// <summary>Puts each plugin the export wrote in its place as a folder of its name holding its text.</summary>
    /// <param name="result">What the export wrote.</param>
    /// <param name="output">The files it wrote.</param>
    /// <param name="release">The game, for Spriggit's translation package.</param>
    /// <param name="cli">The tool; null when it is not installed, which leaves the plugins out.</param>
    public static ExportResult Convert(ExportResult result, MemoryFiles output, GameRelease release, SpriggitCli? cli)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(output);
        List<string> plugins = [.. result.Files.Where(IsPlugin)];
        if (plugins.Count == 0)
        {
            return result;
        }
        List<string> texts = [];
        var converted = 0;
        List<Problem> problems = [];
        if (cli is null)
        {
            problems.Add(new SpriggitMissing());
        }
        else
        {
            // the tool reads and writes files, so it alone works in a temporary folder
            var staging = Directory.CreateTempSubdirectory("patchstudio-spriggit-").FullName;
            try
            {
                foreach (var plugin in plugins)
                {
                    var (binary, text) = (Path.Combine(staging, plugin), Path.Combine(staging, "text", plugin));
                    File.WriteAllBytes(binary, output.Read(plugin)!);
                    if (cli.Serialize(binary, text, release) is { } failed)
                    {
                        problems.Add(failed);
                        continue;
                    }
                    converted++;
                    foreach (var (path, bytes) in Projects.LayerFiles.Read(text))
                    {
                        output.Write($"{plugin}/{path}", bytes);
                        texts.Add($"{plugin}/{path}");
                    }
                }
            }
            finally
            {
                Directory.Delete(staging, recursive: true);
            }
        }
        foreach (var plugin in plugins)
        {
            output.Remove(plugin);
        }
        return result with
        {
            Files = [.. result.Files.Except(plugins, StringComparer.OrdinalIgnoreCase), .. texts],
            Problems = [.. result.Problems, .. problems],
            Complete = result.Complete && converted == plugins.Count,
        };
    }

    // the plugin writer writes its plugins at the top of the data folder
    private static bool IsPlugin(string path) =>
        !path.Contains('/', StringComparison.Ordinal) && !path.Contains('\\', StringComparison.Ordinal)
        && Path.GetExtension(path).ToUpperInvariant() is ".ESP" or ".ESM" or ".ESL";
}
