// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace PatchStudio.Previsibine;

/// <summary>previsibine's C API, <c>external/previsibine-generator/crates/previsibine-ffi/src/lib.rs</c>.</summary>
internal static unsafe partial class Native
{
    /// <summary>What <see cref="InterfaceOf"/> gives for the structs and functions here.</summary>
    public const uint Interface = 0x80FFC012;

    public const uint KindStatic = 0;
    public const uint KindStaticCollection = 1;
    public const uint KindFurniture = 2;
    public const uint KindOther = 3;
    public const uint KindDoor = 4;

    [SuppressMessage("Security", "CA5393", Justification = "The library ships beside the program and is loaded from nowhere else.")]
    [LibraryImport("pvb", EntryPoint = "pvb_interface")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    public static partial uint InterfaceOf();

    [SuppressMessage("Security", "CA5393", Justification = "The library ships beside the program and is loaded from nowhere else.")]
    [LibraryImport("pvb", EntryPoint = "pvb_run")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool Run(PvbPatch* patches, nuint patchCount, PvbAssets* assets, PvbOption* options, nuint optionCount, nint* result, nint* error);

    [SuppressMessage("Security", "CA5393", Justification = "The library ships beside the program and is loaded from nowhere else.")]
    [LibraryImport("pvb", EntryPoint = "pvb_ref_combinable")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool RefCombinable(PvbRef* reference);

    [SuppressMessage("Security", "CA5393", Justification = "The library ships beside the program and is loaded from nowhere else.")]
    [LibraryImport("pvb", EntryPoint = "pvb_result_output")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    public static partial PvbOutput* ResultOutput(nint result, nuint patch);

    [SuppressMessage("Security", "CA5393", Justification = "The library ships beside the program and is loaded from nowhere else.")]
    [LibraryImport("pvb", EntryPoint = "pvb_result_free")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    public static partial void ResultFree(nint result);

    [SuppressMessage("Security", "CA5393", Justification = "The library ships beside the program and is loaded from nowhere else.")]
    [LibraryImport("pvb", EntryPoint = "pvb_error_message")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    public static partial PvbStr ErrorMessage(nint error);

    [SuppressMessage("Security", "CA5393", Justification = "The library ships beside the program and is loaded from nowhere else.")]
    [LibraryImport("pvb", EntryPoint = "pvb_error_free")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    public static partial void ErrorFree(nint error);

    public struct PvbStr
    {
        public byte* Ptr;
        public nuint Len;

        public readonly string Text() => System.Text.Encoding.UTF8.GetString(Ptr, checked((int)Len));
    }

    public struct PvbSubstitution
    {
        public PvbStr From;
        public PvbStr To;
        public float Remap;
    }

    public struct PvbPlacement
    {
        public fixed float Pos[3];
        public fixed float Rot[3];
        public float Scale;
    }

    public struct PvbPart
    {
        public PvbStr Model;
        public PvbSubstitution* Swap;
        public nuint SwapCount;
        public float Remap;
        public PvbPlacement* Placements;
        public nuint PlacementCount;
    }

    public struct PvbRef
    {
        public uint FormId;
        public uint Kind;
        public PvbStr Model;
        public PvbSubstitution* Swap;
        public nuint SwapCount;
        public float Remap;
        public int AlphaCutoff;
        public fixed float Leaf[2];
        public fixed float Pos[3];
        public fixed float Rot[3];
        public float Scale;
        public fixed float Obnd[6];
        public uint RefFlags;
        public uint BaseFlags;
        public uint Facts;
        public uint* Linked;
        public nuint LinkedCount;
        public uint Room;
        public PvbPart* Parts;
        public nuint PartCount;
    }

    public struct PvbMarker
    {
        public uint FormId;
        public byte Portal;
        public byte Master;
        public fixed float Pos[3];
        public fixed float Rot[3];
        public float Scale;
        public fixed float HalfExtents[3];
        public uint* Linked;
        public nuint LinkedCount;
    }

    public struct PvbCell
    {
        public uint FormId;
        public PvbStr Plugin;
        public byte Exterior;
        public uint WorldspaceId;
        public PvbStr WorldspacePlugin;
        public int GridX;
        public int GridY;
        public sbyte* LandDeltas;
        public uint LandId;
        public float LandOffset;
        public float DefaultLand;
        public float Threshold;
        public PvbMarker* Markers;
        public nuint MarkerCount;
        public PvbRef* Refs;
        public nuint RefCount;
        public uint* Physics;
        public nuint PhysicsCount;
        public uint* Combined;
        public nuint CombinedCount;
        public byte Precombine;
        public byte Previs;
    }

    public struct PvbBytes
    {
        public byte* Ptr;
        public nuint Len;
        public nint Handle;
    }

    public struct PvbAssets
    {
        public nint Ctx;
        public delegate* unmanaged[Cdecl]<nint, PvbStr, PvbBytes*, byte> Read;
        public delegate* unmanaged[Cdecl]<nint, PvbBytes, void> Release;
    }

    public struct PvbFile
    {
        public PvbStr Path;
        public byte* Data;
        public nuint Len;
    }

    public struct PvbSink
    {
        public nint Ctx;
        public delegate* unmanaged[Cdecl]<nint, PvbFile, byte> Write;
        public delegate* unmanaged[Cdecl]<nint, byte*, nuint, byte> Note;
        public delegate* unmanaged[Cdecl]<nint, PvbStr, void> Kept;
        public PvbAssets Written;
    }

    public struct PvbOption
    {
        public PvbStr Name;
        public PvbStr Value;
    }

    public struct PvbPrevious
    {
        public byte* State;
        public nuint StateLen;
        public byte* Notes;
        public nuint NotesLen;
        public PvbAssets Output;
    }

    public struct PvbPatch
    {
        public PvbStr Plugin;
        public PvbCell* Cells;
        public nuint CellCount;
        public PvbSink Files;
        public PvbPrevious* Previous;
    }

    public struct PvbMesh
    {
        public uint Key;
        public uint* Refs;
        public nuint RefCount;
    }

    public struct PvbApart
    {
        public uint FormId;
        public PvbStr Why;
    }

    public struct PvbCellOut
    {
        public uint FormId;
        public byte HasCombined;
        public PvbMesh* Meshes;
        public nuint MeshCount;
        public PvbApart* Apart;
        public nuint ApartCount;
        public byte HasPhysics;
        public uint* Physics;
        public nuint PhysicsCount;
        public byte HasTomeOf;
        public uint InTomeOf;
    }

    public struct PvbOutput
    {
        public PvbCellOut* Cells;
        public nuint CellCount;
        public PvbStr* Kept;
        public nuint KeptCount;
        public byte* State;
        public nuint StateLen;
    }
}
