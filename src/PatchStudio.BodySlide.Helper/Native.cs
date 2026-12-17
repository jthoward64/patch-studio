// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;

namespace PatchStudio.BodySlide.Helper;

/// <summary>BodySlide's own code, built as a library; see <c>BuildOutfit.h</c>.</summary>
internal static partial class Native
{
    /// <returns>Why it was not built; null when it was.</returns>
    public static string? Build(BuildRequest request, RequestedOutfit outfit)
    {
        var output = Path.Combine(request.Output, outfit.Path);
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        var problem = new byte[4096];
        var failed = BuildOutfit(
            outfit.Project, outfit.Name, request.Fallout ? 1 : 0, request.ShapeData,
            outfit.Files.Count, [.. outfit.Files.Keys], [.. outfit.Files.Values],
            outfit.Sliders.Count, [.. outfit.Sliders.Keys], [.. outfit.Sliders.Values.Select(s => s.Small ?? float.NaN)], [.. outfit.Sliders.Values.Select(s => s.Big ?? float.NaN)],
            outfit.Zaps.Count, [.. outfit.Zaps.Keys], [.. outfit.Zaps.Values.Select(on => on ? (byte)1 : (byte)0)],
            output, outfit.Morphs ? InGame(outfit.Path) : null, problem, problem.Length);
        return failed == 0 ? null : Encoding.UTF8.GetString(problem.AsSpan(0, Array.IndexOf(problem, (byte)0)));
    }

    // below the last meshes folder, as the game's plugins look for it
    private static string InGame(string path)
    {
        var morphs = $"{path}.tri".Replace('/', '\\');
        var meshes = morphs.LastIndexOf("meshes\\", StringComparison.OrdinalIgnoreCase);
        return meshes < 0 ? morphs : morphs[(meshes + "meshes\\".Length)..];
    }

    [SuppressMessage("Security", "CA5393", Justification = "The library ships beside the program and is loaded from nowhere else.")]
    [LibraryImport("patchstudio-bodyslide", EntryPoint = "patchstudio_build_outfit", StringMarshalling = StringMarshalling.Utf8)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static partial int BuildOutfit(
        string project, string outfit, int fallout, string shapeData,
        int fileCount, string[] paths, string[] real,
        int sliderCount, string[] sliders, float[] small, float[] big,
        int zapCount, string[] zaps, byte[] on,
        string output, string? morphs, [Out] byte[] problem, int problemSize);
}
