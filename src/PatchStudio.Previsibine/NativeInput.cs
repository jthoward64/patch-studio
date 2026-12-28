// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Previsibine;

/// <summary>A run's cells as the C API takes them, absent values as NaN.</summary>
internal static unsafe class NativeInput
{
    public static Native.PvbCell Cell(NativeArena arena, PrevisCell cell)
    {
        var exterior = cell.Exterior;
        var land = exterior?.Land;
        return new Native.PvbCell
        {
            FormId = cell.FormId,
            Plugin = arena.Str(cell.Plugin),
            Exterior = exterior is null ? (byte)0 : (byte)1,
            WorldspaceId = exterior?.WorldspaceId ?? 0,
            WorldspacePlugin = arena.Str(exterior?.WorldspacePlugin ?? ""),
            GridX = exterior?.X ?? 0,
            GridY = exterior?.Y ?? 0,
            LandDeltas = land is null ? null : arena.Array(land.Deltas),
            LandId = land?.FormId ?? 0,
            LandOffset = land?.Offset ?? 0,
            DefaultLand = exterior?.DefaultLand ?? 0,
            Markers = arena.Array([.. cell.Markers.Select(m => Marker(arena, m))]),
            MarkerCount = (nuint)cell.Markers.Count,
            Refs = arena.Array([.. cell.Refs.Select(r => Ref(arena, r))]),
            RefCount = (nuint)cell.Refs.Count,
            Physics = arena.Array(cell.Physics),
            PhysicsCount = (nuint)cell.Physics.Count,
            Combined = arena.Array(cell.Combined),
            CombinedCount = (nuint)cell.Combined.Count,
            Precombine = cell.Precombine ? (byte)1 : (byte)0,
            Previs = cell.Previs ? (byte)1 : (byte)0,
        };
    }

    private static Native.PvbMarker Marker(NativeArena arena, PrevisMarker marker)
    {
        var m = new Native.PvbMarker
        {
            FormId = marker.FormId,
            Portal = marker.Portal ? (byte)1 : (byte)0,
            Master = marker.Master ? (byte)1 : (byte)0,
            Scale = marker.Scale,
            Linked = arena.Array(marker.Linked),
            LinkedCount = (nuint)marker.Linked.Count,
        };
        Put(m.Pos, marker.Position);
        Put(m.Rot, marker.Rotation);
        Put(m.HalfExtents, marker.HalfExtents);
        return m;
    }

    private static Native.PvbRef Ref(NativeArena arena, PrevisRef reference)
    {
        var r = new Native.PvbRef
        {
            FormId = reference.FormId,
            Kind = reference.Kind switch
            {
                PrevisBaseKind.Static => Native.KindStatic,
                PrevisBaseKind.StaticCollection => Native.KindStaticCollection,
                PrevisBaseKind.Furniture => Native.KindFurniture,
                PrevisBaseKind.Door => Native.KindDoor,
                _ => Native.KindOther,
            },
            Model = arena.Str(reference.Model),
            Swap = arena.Array([.. reference.Swap.Select(s => new Native.PvbSubstitution { From = arena.Str(s.From), To = arena.Str(s.To), Remap = s.Remap ?? float.NaN })]),
            SwapCount = (nuint)reference.Swap.Count,
            Remap = reference.Remap ?? float.NaN,
            Scale = reference.Scale,
            RefFlags = reference.RefFlags,
            BaseFlags = reference.BaseFlags,
            Facts = (uint)reference.Facts,
            Linked = arena.Array(reference.Linked),
            LinkedCount = (nuint)reference.Linked.Count,
            Room = reference.Room,
        };
        r.Leaf[0] = reference.Leaf?.X ?? float.NaN;
        r.Leaf[1] = reference.Leaf?.Y ?? float.NaN;
        Put(r.Pos, reference.Position);
        Put(r.Rot, reference.Rotation);
        var bounds = reference.Bounds;
        Put(r.Obnd, bounds?.Min ?? new Vector3(float.NaN));
        Put(r.Obnd + 3, bounds?.Max ?? new Vector3(float.NaN));
        return r;
    }

    private static void Put(float* at, Vector3 v)
    {
        at[0] = v.X;
        at[1] = v.Y;
        at[2] = v.Z;
    }
}
