// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Text;

namespace PatchStudio.Lod.Helper;

/// <summary>EasyLODF4's own code, built as a library; see <c>BuildLod.h</c>.</summary>
internal static partial class Native
{
    public static unsafe LodReply Build(Fallout4LodRequest request)
    {
        var told = new Looked([], [], [], []);
        var problem = new byte[4096];
        var settings = Of(request.Settings);
        var to = GCHandle.Alloc(told);
        try
        {
            var failed = BuildLod(
                request.Plugins.Count, [.. request.Plugins.Select(p => p.Name)], [.. request.Plugins.Select(p => p.Real)],
                request.Files.Count, [.. request.Files.Keys], [.. request.Files.Values.Select(f => f.Real)], [.. request.Files.Values.Select(f => f.Written?.ToUniversalTime().Ticks ?? 0)],
                request.Archives.Count, [.. request.Archives],
                request.Output, request.Cache, request.Save, request.Worlds.Count, [.. request.Worlds],
                in settings, &Told, GCHandle.ToIntPtr(to), out var made, problem, problem.Length);
            return new(
                failed == 0 ? null : Encoding.UTF8.GetString(problem.AsSpan(0, Array.IndexOf(problem, (byte)0))),
                made.TerrainTiles, made.ObjectTiles, made.Written, made.Kept, made.Removed, told.Skipped, told.Missing, told.Files, told.Folders);
        }
        finally
        {
            to.Free();
        }
    }

    private static Settings Of(Fallout4LodSettings from) => new()
    {
        Terrain = Flag(from.Terrain),
        Objects = Flag(from.Objects),
        Generated = Flag(from.Generated),
        Detail = from.Detail,
        TextureSize = from.TextureSize,
        Grass = Flag(from.Grass),
        GrassSpacing = from.GrassSpacing,
        GrassFullness = from.GrassFullness,
        GrassHeight = from.GrassHeight,
        GrassCarpet = Flag(from.GrassCarpet),
        GrassDebris = Flag(from.GrassDebris),
        Settlements = Flag(from.Settlements),
    };

    private static int Flag(bool on) => on ? 1 : 0;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static unsafe void Told(nint to, int kind, byte* text, int tiles, int of)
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
            case 3:
                looked.Missing.Add(named.Replace('\\', '/'));
                break;
            default:
                looked.Skipped.Add(new(named, tiles, of));
                break;
        }
    }

    private sealed record Looked(List<string> Files, List<string> Folders, List<SkippedTerrain> Skipped, List<string> Missing);

    [StructLayout(LayoutKind.Sequential)]
    private struct Settings
    {
        public int Terrain, Objects, Generated, Detail, TextureSize, Grass;
        public float GrassSpacing, GrassFullness, GrassHeight;
        public int GrassCarpet, GrassDebris, Settlements;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Made
    {
        public int TerrainTiles, ObjectTiles, Written, Kept, Removed;
    }

    [SuppressMessage("Security", "CA5393", Justification = "The library ships beside the program and is loaded from nowhere else.")]
    [LibraryImport("patchstudio-lod-fallout4", EntryPoint = "patchstudio_build_lod", StringMarshalling = StringMarshalling.Utf8)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static unsafe partial int BuildLod(
        int pluginCount, string[] plugins, string[] pluginFiles,
        int fileCount, string[] paths, string[] real, long[] written,
        int archiveCount, string[] archives,
        string output, string cache, string? save, int worldCount, string[] worlds,
        in Settings settings, delegate* unmanaged[Cdecl]<nint, int, byte*, int, int, void> told, nint to, out Made made, [Out] byte[] problem, int problemSize);
}
