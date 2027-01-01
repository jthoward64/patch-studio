// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Previsibine;

/// <summary>A run's cells as the C API takes them, absent values as NaN.</summary>
/// <param name="arena">What holds them.</param>
internal sealed unsafe class NativeInput(NativeArena arena)
{
    // one list for every reference of a collection
    private readonly Dictionary<IReadOnlyList<PrevisPart>, nint> _parts = [with(ReferenceEqualityComparer.Instance)];

    public Native.PvbCell Cell(PrevisCell cell)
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
            Threshold = exterior?.Threshold ?? 0,
            Markers = arena.Array([.. cell.Markers.Select(Marker)]),
            MarkerCount = (nuint)cell.Markers.Count,
            Refs = arena.Array([.. cell.Refs.Select(Ref)]),
            RefCount = (nuint)cell.Refs.Count,
            Physics = arena.Array(cell.Physics),
            PhysicsCount = (nuint)cell.Physics.Count,
            Combined = arena.Array(cell.Combined),
            CombinedCount = (nuint)cell.Combined.Count,
            Precombine = cell.Precombine ? (byte)1 : (byte)0,
            Previs = cell.Previs ? (byte)1 : (byte)0,
        };
    }

    /// <summary>Whether a run may combine a reference, by its kind, flags, facts and linked keywords.</summary>
    public static bool IsCombinable(PrevisRef reference)
    {
        fixed (uint* linked = reference.Linked.ToArray())
        {
            var r = new Native.PvbRef
            {
                Kind = Kind(reference.Kind),
                RefFlags = reference.RefFlags,
                BaseFlags = reference.BaseFlags,
                Facts = (uint)reference.Facts,
                Linked = linked,
                LinkedCount = (nuint)reference.Linked.Count,
            };
            return Native.RefCombinable(&r);
        }
    }

    private static uint Kind(PrevisBaseKind kind) => kind switch
    {
        PrevisBaseKind.Static => Native.KindStatic,
        PrevisBaseKind.StaticCollection => Native.KindStaticCollection,
        PrevisBaseKind.Furniture => Native.KindFurniture,
        PrevisBaseKind.Door => Native.KindDoor,
        _ => Native.KindOther,
    };

    private Native.PvbMarker Marker(PrevisMarker marker)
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

    private Native.PvbRef Ref(PrevisRef reference)
    {
        var r = new Native.PvbRef
        {
            FormId = reference.FormId,
            Kind = Kind(reference.Kind),
            Model = arena.Str(reference.Model),
            Swap = Swap(reference.Swap),
            SwapCount = (nuint)reference.Swap.Count,
            Remap = reference.Remap ?? float.NaN,
            AlphaCutoff = reference.AlphaCutoff ?? -1,
            Scale = reference.Scale,
            RefFlags = reference.RefFlags,
            BaseFlags = reference.BaseFlags,
            Facts = (uint)reference.Facts,
            Linked = arena.Array(reference.Linked),
            LinkedCount = (nuint)reference.Linked.Count,
            Room = reference.Room,
            Parts = Parts(reference.Parts),
            PartCount = (nuint)reference.Parts.Count,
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

    private Native.PvbSubstitution* Swap(IReadOnlyList<PrevisSubstitution> swap) =>
        arena.Array([.. swap.Select(s => new Native.PvbSubstitution { From = arena.Str(s.From), To = arena.Str(s.To), Remap = s.Remap ?? float.NaN })]);

    private Native.PvbPart* Parts(IReadOnlyList<PrevisPart> parts)
    {
        if (parts.Count == 0)
        {
            return null;
        }
        if (!_parts.TryGetValue(parts, out var made))
        {
            _parts[parts] = made = (nint)arena.Array([.. parts.Select(Part)]);
        }
        return (Native.PvbPart*)made;
    }

    private Native.PvbPart Part(PrevisPart part) => new()
    {
        Model = arena.Str(part.Model),
        Swap = Swap(part.Swap),
        SwapCount = (nuint)part.Swap.Count,
        Remap = part.Remap ?? float.NaN,
        Placements = arena.Array([.. part.Placements.Select(Placement)]),
        PlacementCount = (nuint)part.Placements.Count,
    };

    private static Native.PvbPlacement Placement(PrevisPlacement placement)
    {
        var p = new Native.PvbPlacement { Scale = placement.Scale };
        Put(p.Pos, placement.Position);
        Put(p.Rot, placement.Rotation);
        return p;
    }

    private static void Put(float* at, Vector3 v)
    {
        at[0] = v.X;
        at[1] = v.Y;
        at[2] = v.Z;
    }
}
