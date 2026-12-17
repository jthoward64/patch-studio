// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Spriggit.Fallout4;
using PatchStudio.Spriggit.Skyrim;

namespace PatchStudio.Core.Export;

/// <summary>The Plugin target's plugins as Spriggit text, which Spriggit reads back with the package the text names.</summary>
public static class SpriggitText
{
    /// <summary>The Spriggit release whose text this is.</summary>
    public const string Version = "0.41.0";

    // Spriggit hands its packages their version without a last .0
    private static readonly string PackageVersion = Version.EndsWith(".0", StringComparison.Ordinal) ? Version[..^2] : Version;

    private const string Meta = "spriggit-meta.json";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    /// <summary>Puts each plugin the export wrote in its place as a folder of its name holding its text.</summary>
    /// <param name="result">What the export wrote.</param>
    /// <param name="output">The files it wrote.</param>
    /// <param name="release">The game.</param>
    public static ExportResult Convert(ExportResult result, MemoryFiles output, GameRelease release)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(output);
        List<string> plugins = [.. result.Files.Where(IsPlugin)];
        if (plugins.Count == 0)
        {
            return result;
        }
        List<string> texts = [];
        List<Problem> problems = [];
        // the serializer reads and writes files
        var staging = Directory.CreateTempSubdirectory("patchstudio-spriggit-").FullName;
        try
        {
            foreach (var plugin in plugins)
            {
                var (binary, text) = (Path.Combine(staging, plugin), Path.Combine(staging, "text", plugin));
                File.WriteAllBytes(binary, output.Read(plugin)!);
                if (Write(binary, text, release) is { } failed)
                {
                    problems.Add(new SpriggitFailed(plugin, failed));
                    continue;
                }
                foreach (var file in Directory.EnumerateFiles(text, "*", SearchOption.AllDirectories))
                {
                    var path = $"{plugin}/{Path.GetRelativePath(text, file).Replace('\\', '/')}";
                    output.Write(path, File.ReadAllBytes(file));
                    texts.Add(path);
                }
            }
        }
        finally
        {
            Directory.Delete(staging, recursive: true);
        }
        foreach (var plugin in plugins)
        {
            output.Remove(plugin);
        }
        return result with
        {
            Files = [.. result.Files.Except(plugins, StringComparer.OrdinalIgnoreCase), .. texts],
            Problems = [.. result.Problems, .. problems],
            Complete = result.Complete && problems.Count == 0,
        };
    }

    /// <returns>Why it failed; null when it succeeded.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1031", Justification = "one plugin the serializer cannot read must not lose the others")]
    private static string? Write(string plugin, string folder, GameRelease release)
    {
        var package = $"Spriggit.Yaml.{release.ToCategory()}";
        var mod = ModPath.FromPath(plugin);
        try
        {
            if (release.ToCategory() == GameCategory.Fallout4)
            {
                Fallout4Text.Write(mod, release, new Spriggit.Fallout4.SpriggitSource { PackageName = package, Version = PackageVersion }, folder);
            }
            else
            {
                SkyrimText.Write(mod, release, new Spriggit.Skyrim.SpriggitSource { PackageName = package, Version = PackageVersion }, folder);
            }
            File.WriteAllText(
                Path.Combine(folder, Meta),
                JsonSerializer.Serialize(new { PackageName = package, Version, Release = release.ToString(), ModKey = mod.ModKey.FileName.String }, Indented));
            return null;
        }
        catch (Exception failed)
        {
            return failed.GetBaseException().Message;
        }
    }

    // the plugin writer writes its plugins at the top of the data folder
    private static bool IsPlugin(string path) =>
        !path.Contains('/', StringComparison.Ordinal) && !path.Contains('\\', StringComparison.Ordinal)
        && Path.GetExtension(path).ToUpperInvariant() is ".ESP" or ".ESM" or ".ESL";
}
