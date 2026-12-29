// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Pandora;
using PatchStudio.PgPatcher;
using PatchStudio.Resources;
using PatchStudio.Svg;
using PatchStudio.Tools;

namespace PatchStudio;

/// <summary>Loads every patcher and starts each program and library that ships beside the app, for a package to be tried without a window.</summary>
internal static class SelfCheck
{
    /// <summary>The argument that runs it instead of the app.</summary>
    public const string Argument = "--self-check";

    /// <param name="patchers">The folder the patchers are in.</param>
    /// <param name="to">Told how each part went, a line each.</param>
    /// <returns>The exit code: 0 when all of it works.</returns>
    public static int Run(string patchers, TextWriter to)
    {
        // the mount is made outside a Flatpak's sandbox, which sees the cache but not the sandbox's temporary folder
        var cache = Path.Combine(CacheFolder.Root, "check");
        (string Part, Action<string> Start)[] parts =
        [
            ("Patchers", _ => Load(patchers)),
            ("BodySlide", _ => OutfitCheck.Run()),
            ("Pandora", BehaviorCheck.Run),
            ("PGPatcher", _ => PgPatcherCheck.Run()),
            ("EasyLODF4 and lodlite", LodCheck.Run),
            ("SVG icons", _ => SvgCheck.Run()),
            ("Mounted folder", ToolCheck.Mount),
            ("Windows tools", _ => ToolCheck.Windows()),
        ];
        var failed = 0;
        foreach (var (part, start) in parts)
        {
            using var staging = StagingFolder.In(cache);
            try
            {
                start(staging.Path);
                to.WriteLine($"ok      {part}");
            }
            catch (Exception e) when (e is ToolFailedException or IOException or UnauthorizedAccessException)
            {
                failed++;
                to.WriteLine($"FAILED  {part}: {e.Message}");
            }
        }
        return failed == 0 ? 0 : 1;
    }

    private static void Load(string folder)
    {
        var (loaded, failed) = PatcherLoader.LoadAll(folder);
        if (loaded.Count == 0 || failed.Count > 0)
        {
            throw new IOException(string.Join("; ", failed.Select(f => $"{Path.GetFileName(f.Directory)}: {ProblemText.Of(f.Error)}").DefaultIfEmpty($"none in {folder}")));
        }
    }
}
