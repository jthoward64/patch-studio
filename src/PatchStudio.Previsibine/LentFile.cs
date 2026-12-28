// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;

namespace PatchStudio.Previsibine;

/// <summary>A file's bytes at an address until disposed; a large file's are mapped, so the system can drop them from memory.</summary>
internal sealed unsafe class LentFile : IDisposable
{
    private const long Large = 1 << 20;
    private readonly MemoryMappedFile? _map;
    private readonly MemoryMappedViewAccessor? _view;

    public LentFile(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        Length = (nuint)file.Length;
        if (file.Length < Large)
        {
            At = (byte*)NativeMemory.Alloc(Length);
            try
            {
                file.ReadExactly(new Span<byte>(At, (int)Length));
            }
            catch
            {
                NativeMemory.Free(At);
                throw;
            }
            return;
        }
        _map = MemoryMappedFile.CreateFromFile(file, null, 0, MemoryMappedFileAccess.Read, HandleInheritability.None, leaveOpen: true);
        _view = _map.CreateViewAccessor(0, file.Length, MemoryMappedFileAccess.Read);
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
