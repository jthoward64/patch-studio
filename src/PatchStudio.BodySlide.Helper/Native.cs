// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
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
            request.Folder, outfit.Project, outfit.Name, request.Fallout ? 1 : 0,
            outfit.Files.Count, [.. outfit.Files.Keys], [.. outfit.Files.Values],
            outfit.Sliders.Count, [.. outfit.Sliders.Keys], [.. outfit.Sliders.Values.Select(s => s.Small ?? float.NaN)], [.. outfit.Sliders.Values.Select(s => s.Big ?? float.NaN)],
            outfit.Zaps.Count, [.. outfit.Zaps.Keys], [.. outfit.Zaps.Values.Select(on => on ? (byte)1 : (byte)0)],
            output, outfit.Morphs ? InGame(outfit.Path) : null, problem, problem.Length);
        return Reason(failed, problem);
    }

    /// <returns>The sliders of the only outfit asked for, with those it has from other projects.</returns>
    public static unsafe SlidersReply Sliders(BuildRequest request)
    {
        var outfit = request.Outfits[0];
        var told = new List<ToldSlider>();
        var problem = new byte[4096];
        var to = GCHandle.Alloc(told);
        try
        {
            var failed = ReadSliders(
                request.Folder, outfit.Project, outfit.Name, outfit.Files.Count, [.. outfit.Files.Keys], [.. outfit.Files.Values],
                &Told, GCHandle.ToIntPtr(to), problem, problem.Length);
            return new(Reason(failed, problem), told);
        }
        finally
        {
            to.Free();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static unsafe void Told(nint to, byte* name, int kind, int inverted, float small, float big, int heldCount, byte** held, float* at)
    {
        var holds = new Dictionary<string, float>(StringComparer.Ordinal);
        for (var i = 0; i < heldCount; i++)
        {
            holds[Utf8StringMarshaller.ConvertToManaged(held[i])!] = at[i];
        }
        ((List<ToldSlider>)GCHandle.FromIntPtr(to).Target!).Add(new(Utf8StringMarshaller.ConvertToManaged(name)!, (SliderKind)kind, inverted != 0, small, big, holds));
    }

    private static string? Reason(int failed, byte[] problem) => failed == 0 ? null : Encoding.UTF8.GetString(problem.AsSpan(0, Array.IndexOf(problem, (byte)0)));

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
        string folder, string project, string outfit, int fallout,
        int fileCount, string[] paths, string[] real,
        int sliderCount, string[] sliders, float[] small, float[] big,
        int zapCount, string[] zaps, byte[] on,
        string output, string? morphs, [Out] byte[] problem, int problemSize);

    [SuppressMessage("Security", "CA5393", Justification = "The library ships beside the program and is loaded from nowhere else.")]
    [LibraryImport("patchstudio-bodyslide", EntryPoint = "patchstudio_read_sliders", StringMarshalling = StringMarshalling.Utf8)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static unsafe partial int ReadSliders(
        string folder, string project, string outfit, int fileCount, string[] paths, string[] real,
        delegate* unmanaged[Cdecl]<nint, byte*, int, int, float, float, int, byte**, float*, void> told, nint to, [Out] byte[] problem, int problemSize);
}
