// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;

namespace PatchStudio.Previsibine;

/// <summary>A file's bytes at an address until disposed; those of a large file on disk are mapped, so the system can drop them from memory.</summary>
internal sealed unsafe class LentFile : IDisposable
{
    private const long Large = 1 << 20;
    private readonly MemoryMappedFile? _map;
    private readonly MemoryMappedViewAccessor? _view;

    /// <param name="file">The file from its start, which is closed.</param>
    public LentFile(Stream file)
    {
        using var closed = file;
        Length = (nuint)file.Length;
        if (file is not FileStream { Length: >= Large } disk)
        {
            At = (byte*)NativeMemory.Alloc(Length);
            try
            {
                file.ReadExactly(new Span<byte>(At, checked((int)Length)));
            }
            catch
            {
                NativeMemory.Free(At);
                throw;
            }
            return;
        }
        _map = MemoryMappedFile.CreateFromFile(disk, null, 0, MemoryMappedFileAccess.Read, HandleInheritability.None, leaveOpen: true);
        _view = _map.CreateViewAccessor(0, disk.Length, MemoryMappedFileAccess.Read);
        byte* at = null;
        _view.SafeMemoryMappedViewHandle.AcquirePointer(ref at);
        At = at + _view.PointerOffset;
    }

    public byte* At { get; }

    public nuint Length { get; }

    public ReadOnlySpan<byte> Bytes => new(At, checked((int)Length));

    public void Dispose()
    {
        if (_view is null)
        {
            NativeMemory.Free(At);
            return;
        }
        _view.SafeMemoryMappedViewHandle.ReleasePointer();
        _view.Dispose();
        _map!.Dispose();
    }
}
