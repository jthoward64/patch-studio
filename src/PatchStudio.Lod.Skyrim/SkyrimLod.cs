// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Text;

namespace PatchStudio.Lod.Skyrim;

/// <summary>lodlite's own code, built as a library; see <c>BuildSkyrimLod.h</c>.</summary>
internal static partial class SkyrimLod
{
    private const int WithoutGraphics = 2;

    public static unsafe SkyrimLodReply Build(SkyrimLodRequest request)
    {
        var told = new Looked([], [], [], []);
        var problem = new byte[4096];
        var settings = Of(request.Settings);
        List<nint> texts = [];
        var to = GCHandle.Alloc(told);
        try
        {
            var failed = BuildLod(
                request.Plugins.Count, Of(request.Plugins, texts), request.Files.Count, Of(request.Files, texts), request.Archives.Count, Of(request.Archives, texts),
                request.Mods.Count, [.. request.Mods], request.GroundDiffuse, request.GroundNormal, request.Output, request.Trees, request.Worlds.Count, [.. request.Worlds],
                in settings, &Told, GCHandle.ToIntPtr(to), out var built, problem, problem.Length);
            return new(
                failed switch
                {
                    0 => null,
                    WithoutGraphics => "no graphics card to draw with",
                    _ => Encoding.UTF8.GetString(problem.AsSpan(0, Array.IndexOf(problem, (byte)0))),
                },
                failed == WithoutGraphics, built, told.Unread, told.Undrawn, told.Files, told.Folders);
        }
        finally
        {
            to.Free();
            texts.ForEach(Marshal.FreeCoTaskMem);
        }
    }

    private static NativeFile[] Of(IReadOnlyList<ModFile> files, List<nint> texts)
    {
        nint Text(string text)
        {
            var copy = Marshal.StringToCoTaskMemUTF8(text);
            texts.Add(copy);
            return copy;
        }
        return [.. files.Select(f => new NativeFile { Path = Text(f.Path), Real = Text(f.Real), Written = f.Written?.ToUniversalTime().Ticks ?? 0, Mod = f.Mod })];
    }

    private static Settings Of(SkyrimLodSettings from) => new()
    {
        Terrain = Flag(from.Terrain),
        VertexColors = Flag(from.VertexColors),
        Trees = Flag(from.Trees),
        TreeSize = from.TreeSize,
        Generated = Flag(from.Generated),
        Atlas = Flag(from.Atlas),
        Stitched = Flag(from.Stitched),
        Map = Flag(from.Map),
        Seasons = Flag(from.Seasons),
        LargeReferences = Flag(from.LargeReferences),
    };

    private static int Flag(bool on) => on ? 1 : 0;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static unsafe void Told(nint to, int kind, byte* text)
    {
        var looked = (Looked)GCHandle.FromIntPtr(to).Target!;
        var named = Utf8StringMarshaller.ConvertToManaged(text)!;
        switch (kind)
        {
            case 0:
                looked.Files.Add(named.Replace('\\', '/'));
                break;
            case 1:
                looked.Folders.Add(named.Replace('\\', '/'));
                break;
            case 2:
                looked.Unread.Add(named);
                break;
            default:
                looked.Undrawn.Add(named);
                break;
        }
    }

    private sealed record Looked(List<string> Files, List<string> Folders, List<string> Unread, List<string> Undrawn);

    [StructLayout(LayoutKind.Sequential)]
    private struct Settings
    {
        public int Terrain, VertexColors, Trees, TreeSize, Generated, Atlas, Stitched, Map, Seasons, LargeReferences;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeFile
    {
        public nint Path, Real;
        public long Written;
        public int Mod;
    }

    [SuppressMessage("Security", "CA5393", Justification = "The library ships beside the program and is loaded from nowhere else.")]
    [LibraryImport("patchstudio-lod-skyrim", EntryPoint = "patchstudio_build_skyrim_lod", StringMarshalling = StringMarshalling.Utf8)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static unsafe partial int BuildLod(
        int pluginCount, NativeFile[] plugins, int fileCount, NativeFile[] files, int archiveCount, NativeFile[] archives,
        int modCount, string[] mods, string groundDiffuse, string groundNormal, string output, string trees, int worldCount, string[] worlds,
        in Settings settings, delegate* unmanaged[Cdecl]<nint, int, byte*, void> told, nint to, out int built, [Out] byte[] problem, int problemSize);
}
