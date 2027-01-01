// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.Versioning;
using System.Security.AccessControl;
using Fsp;
using FspInfo = Fsp.Interop.FileInfo;
using VolumeInfo = Fsp.Interop.VolumeInfo;

namespace PatchStudio.VirtualFolder.Helper.WinFsp;

/// <summary>Answers WinFsp's requests for a mounted folder out of a virtual one. A file node is an <see cref="Entry"/>, a file's descriptor the
/// <see cref="OpenFile"/> it is read and written through; a folder has none.</summary>
/// <param name="overlay">The virtual folder.</param>
/// <param name="copies">Where what is written goes, whose free space the folder has.</param>
/// <param name="slow">Times each request.</param>
[SupportedOSPlatform("windows")]
internal sealed class WinFspServer(Overlay overlay, string copies, SlowRequests slow) : FileSystemBase
{
    private const ushort Sector = 4096;
    private const uint FolderFlags = (uint)System.IO.FileAttributes.Directory;
    private const uint FileFlags = (uint)System.IO.FileAttributes.Archive;

    private static readonly byte[] Everyone = Security("O:BAG:BAD:P(A;;FA;;;SY)(A;;FA;;;BA)(A;;FA;;;WD)");

    private readonly DriveInfo _disk = new(Path.GetFullPath(copies));
    private readonly ulong _started = (ulong)DateTime.UtcNow.ToFileTimeUtc();

    // programs take a serial and index alike on two mounts for one file
    private readonly uint _serial = BitConverter.ToUInt32(System.Security.Cryptography.RandomNumberGenerator.GetBytes(sizeof(uint)));

    public override int Init(object Host)
    {
        var host = (FileSystemHost)Host;
        host.SectorSize = Sector;
        host.SectorsPerAllocationUnit = 1;
        host.VolumeCreationTime = _started;
        host.VolumeSerialNumber = _serial;
        host.CaseSensitiveSearch = false;
        host.CasePreservedNames = true;
        host.UnicodeOnDisk = true;
        host.PersistentAcls = true;
        host.PostCleanupWhenModifiedOnly = true;
        // a single name is asked for without listing its folder
        host.PassQueryDirectoryFileName = true;
        // kept until changed through the mount, the only way the folder changes
        host.FileInfoTimeout = uint.MaxValue;
        host.FileSystemName = "PatchStudio";
        return STATUS_SUCCESS;
    }

    public override int ExceptionHandler(Exception ex) => ex switch
    {
        UnauthorizedAccessException => STATUS_ACCESS_DENIED,
        IOException => NtStatusFromWin32((uint)ex.HResult & 0xFFFF),
        _ => Logged(ex),
    };

    public override int GetVolumeInfo(out VolumeInfo VolumeInfo)
    {
        using var timed = slow.Begin(nameof(GetVolumeInfo), null);
        VolumeInfo = new VolumeInfo { TotalSize = (ulong)_disk.TotalSize, FreeSize = (ulong)_disk.AvailableFreeSpace };
        VolumeInfo.SetVolumeLabel("PatchStudio");
        return STATUS_SUCCESS;
    }

    public override int GetSecurityByName(string FileName, out uint FileAttributes, ref byte[] SecurityDescriptor)
    {
        using var timed = slow.Begin(nameof(GetSecurityByName), FileName);
        FileAttributes = 0;
        if (overlay.LookUp(overlay.Root, FileName) is not { } entry || InfoOf(entry) is not { } info)
        {
            return Missing(FileName);
        }
        FileAttributes = info.FileAttributes;
        if (SecurityDescriptor is not null)
        {
            SecurityDescriptor = Everyone;
        }
        return STATUS_SUCCESS;
    }

    public override int Create(
        string FileName, uint CreateOptions, uint GrantedAccess, uint FileAttributes, byte[] SecurityDescriptor, ulong AllocationSize, out object FileNode,
        out object FileDesc, out FspInfo FileInfo, out string NormalizedName)
    {
        using var timed = slow.Begin(nameof(Create), FileName);
        (FileNode, FileDesc, FileInfo, NormalizedName) = (null!, null!, default, null!);
        if (overlay.Find(overlay.Root, Path.GetDirectoryName(FileName) ?? @"\") is not { IsFolder: true })
        {
            return STATUS_OBJECT_PATH_NOT_FOUND;
        }
        var outcome = (CreateOptions & FILE_DIRECTORY_FILE) != 0
            ? overlay.CreateFolder(overlay.Root, FileName, out var made)
            : overlay.CreateFile(overlay.Root, FileName, out made);
        if (outcome != Outcome.Done)
        {
            return StatusOf(outcome);
        }
        NormalizedName = PathOf(made!);
        Uncached(GrantedAccess);
        return Opened(made!, out FileNode, out FileDesc, out FileInfo);
    }

    public override int Open(
        string FileName, uint CreateOptions, uint GrantedAccess, out object FileNode, out object FileDesc, out FspInfo FileInfo, out string NormalizedName)
    {
        using var timed = slow.Begin(nameof(Open), FileName);
        (FileNode, FileDesc, FileInfo, NormalizedName) = (null!, null!, default, null!);
        if (overlay.Find(overlay.Root, FileName) is not { } entry)
        {
            return Missing(FileName);
        }
        NormalizedName = PathOf(entry);
        Uncached(GrantedAccess);
        return Opened(entry, out FileNode, out FileDesc, out FileInfo);
    }

    // what a program writes reaches the folder before it closes the file, so it can be read
    private static void Uncached(uint granted)
    {
        if (UncachedOpen.Writes(granted))
        {
            UncachedOpen.Mark();
        }
    }

    public override int Overwrite(object FileNode, object FileDesc, uint FileAttributes, bool ReplaceFileAttributes, ulong AllocationSize, out FspInfo FileInfo)
    {
        using var timed = slow.Begin(nameof(Overwrite), FileNode);
        ((OpenFile)FileDesc).SetLength(0);
        return Answer((Entry)FileNode, out FileInfo);
    }

    public override void Cleanup(object FileNode, object FileDesc, string FileName, uint Flags)
    {
        using var timed = slow.Begin(nameof(Cleanup), FileNode);
        if ((Flags & CleanupDelete) != 0 && FileNode is Entry { Parent: { } folder } entry)
        {
            _ = entry.IsFolder ? overlay.DeleteFolder(folder, entry.Name) : overlay.DeleteFile(folder, entry.Name);
        }
        (FileDesc as OpenFile)?.Release();
    }

    public override void Close(object FileNode, object FileDesc)
    {
        using var timed = slow.Begin(nameof(Close), FileNode);
        (FileDesc as OpenFile)?.Dispose();
    }

    public override unsafe int Read(object FileNode, object FileDesc, IntPtr Buffer, ulong Offset, uint Length, out uint BytesTransferred)
    {
        using var timed = slow.Begin(nameof(Read), FileNode);
        BytesTransferred = (uint)((OpenFile)FileDesc).Read(new Span<byte>((void*)Buffer, (int)Length), (long)Offset);
        return BytesTransferred == 0 && Length > 0 ? STATUS_END_OF_FILE : STATUS_SUCCESS;
    }

    public override unsafe int Write(
        object FileNode, object FileDesc, IntPtr Buffer, ulong Offset, uint Length, bool WriteToEndOfFile, bool ConstrainedIo, out uint BytesTransferred,
        out FspInfo FileInfo)
    {
        using var timed = slow.Begin(nameof(Write), FileNode);
        var (entry, size) = ((Entry)FileNode, (ulong)(((Entry)FileNode).Stamp()?.Size ?? 0));
        if (ConstrainedIo)
        {
            // the system's own writing of cached pages, which never makes the file longer
            Length = Offset >= size ? 0 : (uint)Math.Min(Length, size - Offset);
        }
        else if (WriteToEndOfFile)
        {
            Offset = size;
        }
        if (Length > 0)
        {
            // no Cleanup follows the writing of cached pages alone, and it can come after one
            ((OpenFile)FileDesc).Write(new ReadOnlySpan<byte>((void*)Buffer, (int)Length), (long)Offset, more: !ConstrainedIo);
        }
        BytesTransferred = Length;
        return Answer(entry, out FileInfo);
    }

    public override int Flush(object FileNode, object FileDesc, out FspInfo FileInfo)
    {
        using var timed = slow.Begin(nameof(Flush), FileNode);
        return FileNode is Entry entry ? Answer(entry, out FileInfo) : NoInfo(out FileInfo);
    }

    public override int GetFileInfo(object FileNode, object FileDesc, out FspInfo FileInfo)
    {
        using var timed = slow.Begin(nameof(GetFileInfo), FileNode);
        return Answer((Entry)FileNode, out FileInfo);
    }

    public override int SetBasicInfo(
        object FileNode, object FileDesc, uint FileAttributes, ulong CreationTime, ulong LastAccessTime, ulong LastWriteTime, ulong ChangeTime, out FspInfo FileInfo)
    {
        using var timed = slow.Begin(nameof(SetBasicInfo), FileNode);
        var entry = (Entry)FileNode;
        if (LastWriteTime != 0 && !entry.IsFolder)
        {
            entry.SetWritten(DateTime.FromFileTimeUtc((long)LastWriteTime));
        }
        return Answer(entry, out FileInfo);
    }

    public override int SetFileSize(object FileNode, object FileDesc, ulong NewSize, bool SetAllocationSize, out FspInfo FileInfo)
    {
        using var timed = slow.Begin(nameof(SetFileSize), FileNode);
        var entry = (Entry)FileNode;
        // the room set aside for a file only cuts it when less than what it holds
        if (!SetAllocationSize || NewSize < (ulong)(entry.Stamp()?.Size ?? 0))
        {
            ((OpenFile)FileDesc).SetLength((long)NewSize);
        }
        return Answer(entry, out FileInfo);
    }

    public override int CanDelete(object FileNode, object FileDesc, string FileName)
    {
        using var timed = slow.Begin(nameof(CanDelete), FileNode);
        return FileNode is Entry { IsFolder: true } folder && overlay.Holds(folder) ? STATUS_DIRECTORY_NOT_EMPTY : STATUS_SUCCESS;
    }

    public override int Rename(object FileNode, object FileDesc, string FileName, string NewFileName, bool ReplaceIfExists)
    {
        using var timed = slow.Begin(nameof(Rename), FileName);
        return StatusOf(overlay.Rename(overlay.Root, FileName, overlay.Root, NewFileName, ReplaceIfExists));
    }

    public override int GetSecurity(object FileNode, object FileDesc, ref byte[] SecurityDescriptor)
    {
        using var timed = slow.Begin(nameof(GetSecurity), FileNode);
        SecurityDescriptor = Everyone;
        return STATUS_SUCCESS;
    }

    public override int SetSecurity(object FileNode, object FileDesc, AccessControlSections Sections, byte[] SecurityDescriptor) => STATUS_SUCCESS;

    public override bool ReadDirectoryEntry(
        object FileNode, object FileDesc, string Pattern, string Marker, ref object Context, out string FileName, out FspInfo FileInfo)
    {
        using var timed = slow.Begin(nameof(ReadDirectoryEntry), FileNode);
        var listing = (IEnumerator<(string Name, Entry Entry)>)(Context ??= Listing((Entry)FileNode, Marker));
        while (listing.MoveNext())
        {
            if (InfoOf(listing.Current.Entry) is { } info)
            {
                (FileName, FileInfo) = (listing.Current.Name, info);
                return true;
            }
        }
        (FileName, FileInfo) = (null!, default);
        return false;
    }

    public override int GetDirInfoByName(object FileNode, object FileDesc, string FileName, out string NormalizedName, out FspInfo FileInfo)
    {
        using var timed = slow.Begin(nameof(GetDirInfoByName), FileNode);
        NormalizedName = null!;
        if (overlay.LookUp((Entry)FileNode, FileName) is not { } entry)
        {
            return NoInfo(out FileInfo);
        }
        NormalizedName = entry.Name;
        return Answer(entry, out FileInfo);
    }

    // a folder's names in order, after the one a listing stopped at
    private IEnumerator<(string Name, Entry Entry)> Listing(Entry folder, string? marker)
    {
        List<(string Name, Entry Entry)> names = folder.Parent is { } above ? [(".", folder), ("..", above)] : [];
        names.AddRange(overlay.List(folder).Select(e => (e.Name, e)).OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase));
        var after = marker is null ? 0 : names.FindIndex(n => string.Equals(n.Name, marker, StringComparison.OrdinalIgnoreCase)) + 1;
        if (marker is not null && after == 0)
        {
            after = names.FindIndex(n => n.Name is not ("." or "..") && StringComparer.OrdinalIgnoreCase.Compare(n.Name, marker) > 0);
            after = after < 0 ? names.Count : after;
        }
        return names.Skip(after).GetEnumerator();
    }

    private int Opened(Entry entry, out object FileNode, out object FileDesc, out FspInfo FileInfo)
    {
        (FileNode, FileDesc) = (entry, entry.IsFolder ? null! : overlay.Open(entry));
        return Answer(entry, out FileInfo);
    }

    private int Answer(Entry entry, out FspInfo FileInfo)
    {
        if (InfoOf(entry) is not { } info)
        {
            return NoInfo(out FileInfo);
        }
        FileInfo = info;
        return STATUS_SUCCESS;
    }

    private static int NoInfo(out FspInfo FileInfo)
    {
        FileInfo = default;
        return STATUS_OBJECT_NAME_NOT_FOUND;
    }

    private FspInfo? InfoOf(Entry entry)
    {
        if (entry.IsFolder)
        {
            return new FspInfo
            {
                FileAttributes = FolderFlags,
                CreationTime = _started,
                LastAccessTime = _started,
                LastWriteTime = _started,
                ChangeTime = _started,
                IndexNumber = (ulong)entry.Id,
            };
        }
        if (entry.Stamp() is not var (size, written))
        {
            return null;
        }
        var time = (ulong)written.ToFileTimeUtc();
        return new FspInfo
        {
            FileAttributes = FileFlags,
            FileSize = (ulong)size,
            AllocationSize = ((ulong)size + Sector - 1) / Sector * Sector,
            CreationTime = time,
            LastAccessTime = time,
            LastWriteTime = time,
            ChangeTime = time,
            IndexNumber = (ulong)entry.Id,
            HardLinks = 1,
        };
    }

    // its path as the folder spells it
    private static string PathOf(Entry entry) => entry.Parent is { } above ? $"{(above.Parent is null ? "" : PathOf(above))}\\{entry.Name}" : "\\";

    // a name missing, or a folder above it
    private int Missing(string name) =>
        overlay.Find(overlay.Root, Path.GetDirectoryName(name) ?? @"\") is { IsFolder: true } ? STATUS_OBJECT_NAME_NOT_FOUND : STATUS_OBJECT_PATH_NOT_FOUND;

    private static int StatusOf(Outcome outcome) => outcome switch
    {
        Outcome.Done => STATUS_SUCCESS,
        Outcome.NotFound => STATUS_OBJECT_NAME_NOT_FOUND,
        Outcome.Exists => STATUS_OBJECT_NAME_COLLISION,
        Outcome.NotAFolder => STATUS_NOT_A_DIRECTORY,
        Outcome.IsAFolder => STATUS_FILE_IS_A_DIRECTORY,
        Outcome.NotEmpty => STATUS_DIRECTORY_NOT_EMPTY,
        _ => STATUS_OBJECT_NAME_INVALID,
    };

    private static int Logged(Exception failed)
    {
        Console.Error.WriteLine(failed);
        return STATUS_UNEXPECTED_IO_ERROR;
    }

    private static byte[] Security(string sddl)
    {
        var descriptor = new RawSecurityDescriptor(sddl);
        var bytes = new byte[descriptor.BinaryLength];
        descriptor.GetBinaryForm(bytes, 0);
        return bytes;
    }
}
