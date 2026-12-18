// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Win32.SafeHandles;

namespace PatchStudio.VirtualFolder;

/// <summary>A file of a virtual folder held open, by any number of threads at once. It reads what any other holder wrote.</summary>
public sealed class OpenFile : IDisposable
{
    private readonly Entry _file;
    private readonly string _copies;
    private readonly Lock _opening = new();
    // the copy's handle is opened beside the real file's, which a read on another thread may still be using
    private SafeFileHandle? _real;
    private SafeFileHandle? _copy;

    internal OpenFile(Entry file, string copies)
    {
        (_file, _copies) = (file, copies);
        _ = Handle();
    }

    /// <summary>Reads from the offset until the buffer is full or the file ends.</summary>
    /// <returns>How many bytes were read.</returns>
    public int Read(Span<byte> buffer, long offset)
    {
        var handle = Handle();
        if (handle == _real)
        {
            _file.Seen = true;
        }
        var read = 0;
        while (read < buffer.Length && RandomAccess.Read(handle, buffer[read..], offset + read) is > 0 and var some)
        {
            read += some;
        }
        return read;
    }

    /// <summary>Writes at the offset, to a copy of the file on disk the virtual folder started with.</summary>
    public void Write(ReadOnlySpan<byte> bytes, long offset)
    {
        _file.Change(_copies, keepContent: true);
        RandomAccess.Write(Handle(), bytes, offset);
    }

    /// <summary>Cuts the file short or extends it with zeros.</summary>
    public void SetLength(long length)
    {
        _file.Change(_copies, keepContent: length > 0);
        RandomAccess.SetLength(Handle(), length);
    }

    /// <summary>Closes the files on disk it reads and writes, which it opens again when next read or written.</summary>
    public void Release()
    {
        lock (_opening)
        {
            _real?.Dispose();
            _copy?.Dispose();
            (_real, _copy) = (null, null);
        }
    }

    private SafeFileHandle Handle()
    {
        lock (_opening)
        {
            return _file.Copy is { } copy
                ? _copy ??= File.OpenHandle(copy, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete)
                : _real ??= File.OpenHandle(_file.Real!, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        }
    }

    public void Dispose()
    {
        lock (_opening)
        {
            _real?.Dispose();
            _copy?.Dispose();
        }
    }
}
