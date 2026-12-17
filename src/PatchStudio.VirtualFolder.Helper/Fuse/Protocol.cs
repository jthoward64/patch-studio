// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.InteropServices;

namespace PatchStudio.VirtualFolder.Helper.Fuse;

// The kernel's side of FUSE, as in linux/fuse.h: requests and answers are these structures, each after a header.

internal enum Operation : uint
{
    Lookup = 1,
    Forget = 2,
    GetAttributes = 3,
    SetAttributes = 4,
    MakeLink = 6,
    MakeNode = 8,
    MakeFolder = 9,
    Unlink = 10,
    RemoveFolder = 11,
    Rename = 12,
    HardLink = 13,
    Open = 14,
    Read = 15,
    Write = 16,
    Statistics = 17,
    Release = 18,
    Synchronize = 20,
    Initialize = 26,
    OpenFolder = 27,
    ReadFolder = 28,
    ReleaseFolder = 29,
    SynchronizeFolder = 30,
    Create = 35,
    Interrupt = 36,
    Destroy = 38,
    ForgetMany = 42,
    ReadFolderPlus = 44,
    RenameWithFlags = 45,
}

/// <summary>What answers give for a request that failed.</summary>
internal static class Errno
{
    public const int NotPermitted = 1;
    public const int NoEntry = 2;
    public const int Interrupted = 4;
    public const int Io = 5;
    public const int BadDescriptor = 9;
    public const int TryAgain = 11;
    public const int Access = 13;
    public const int Exists = 17;
    public const int NoDevice = 19;
    public const int NotAFolder = 20;
    public const int IsAFolder = 21;
    public const int Invalid = 22;
    public const int NotImplemented = 38;
    public const int NotEmpty = 39;

    public static int Of(Outcome outcome) => outcome switch
    {
        Outcome.Done => 0,
        Outcome.NotFound => NoEntry,
        Outcome.Exists => Exists,
        Outcome.NotAFolder => NotAFolder,
        Outcome.IsAFolder => IsAFolder,
        Outcome.NotEmpty => NotEmpty,
        _ => Invalid,
    };

    public static int Of(Exception failed) => failed switch
    {
        FileNotFoundException or DirectoryNotFoundException => NoEntry,
        UnauthorizedAccessException => Access,
        // .NET keeps the system's own number there, a full disk's for one
        IOException { HResult: > 0 and < 4096 } io => io.HResult,
        _ => Io,
    };
}

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct RequestHeader(uint Length, Operation Operation, ulong Unique, ulong Node, uint User, uint Group, uint Process, uint Extensions);

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct AnswerHeader(uint Length, int Error, ulong Unique);

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct Attributes(
    ulong Node, ulong Size, ulong Blocks, ulong Accessed, ulong Written, ulong Changed, uint AccessedNanoseconds, uint WrittenNanoseconds, uint ChangedNanoseconds,
    uint Mode, uint Links, uint User, uint Group, uint Device, uint BlockSize, uint Flags);

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct EntryAnswer(
    ulong Node, ulong Generation, ulong EntrySeconds, ulong AttributeSeconds, uint EntryNanoseconds, uint AttributeNanoseconds, Attributes Attributes);

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct AttributesAnswer(ulong Seconds, uint Nanoseconds, uint Padding, Attributes Attributes);

[Flags]
internal enum SetFields : uint
{
    None = 0,
    Size = 1 << 3,
    Written = 1 << 5,
    Handle = 1 << 6,
    WrittenNow = 1 << 8,
}

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct SetAttributesRequest(
    SetFields Valid, uint Padding, ulong Handle, ulong Size, ulong LockOwner, ulong Accessed, ulong Written, ulong Changed,
    uint AccessedNanoseconds, uint WrittenNanoseconds, uint ChangedNanoseconds, uint Mode, uint Unused4, uint User, uint Group, uint Unused5);

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct OpenRequest(uint Flags, uint OpenFlags);

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct OpenAnswer(ulong Handle, uint Flags, int Backing);

// the fields of a write's are the same, with its flags for the read's
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct TransferRequest(ulong Handle, ulong Offset, uint Size, uint TransferFlags, ulong LockOwner, uint Flags, uint Padding);

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct WriteAnswer(uint Size, uint Padding);

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct CreateRequest(uint Flags, uint Mode, uint Mask, uint OpenFlags);

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct MakeFolderRequest(uint Mode, uint Mask);

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct RenameRequest(ulong Folder);

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct RenameWithFlagsRequest(ulong Folder, uint Flags, uint Padding);

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct InitializeRequest(uint Major, uint Minor, uint ReadAhead, uint Flags);

// the last fields are unused
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct InitializeAnswer(
    uint Major, uint Minor, uint ReadAhead, uint Flags, ushort Background, ushort Congestion, uint WriteSize, uint TimeGranularity, ushort Pages, ushort MapAlignment,
    uint Flags2, uint StackDepth, ulong Unused1, ulong Unused2, ulong Unused3);

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct StatisticsAnswer(
    ulong Blocks, ulong Free, ulong Available, ulong Files, ulong FreeFiles, uint BlockSize, uint NameLength, uint FragmentSize, uint Padding, ulong Spare1, ulong Spare2,
    ulong Spare3);

// the name follows, padded to eight bytes
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct FolderEntry(ulong Node, ulong Next, uint NameLength, uint Type);
