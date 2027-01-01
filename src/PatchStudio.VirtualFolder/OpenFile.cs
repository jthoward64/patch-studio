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
    // the real file's handle is the entry's; the copy's is opened beside it, which a read on another thread may still be using
    private SafeFileHandle? _real;
    private SafeFileHandle? _copy;
    // apart from the one read through, as on Windows an open handle that can write keeps others from reading the copy
    private SafeFileHandle? _writing;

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
    /// <param name="bytes">What is written.</param>
    /// <param name="offset">Where.</param>
    /// <param name="more">Whether the copy stays open for more, until <see cref="Release"/>.</param>
    public void Write(ReadOnlySpan<byte> bytes, long offset, bool more = true)
    {
        var copy = _file.Change(_copies, keepContent: true);
        if (more)
        {
            RandomAccess.Write(Writing(copy), bytes, offset);
            return;
        }
        using var once = Opened(copy, FileAccess.Write);
        RandomAccess.Write(once, bytes, offset);
    }

    /// <summary>Cuts the file short or extends it with zeros.</summary>
    public void SetLength(long length)
    {
        using var once = Opened(_file.Change(_copies, keepContent: length > 0), FileAccess.Write);
        RandomAccess.SetLength(once, length);
    }

    /// <summary>Closes the files on disk it reads and writes, which it opens again when next read or written.</summary>
    public void Release()
    {
        lock (_opening)
        {
            if (_real is not null)
            {
                _file.LetGoReal();
            }
            _copy?.Dispose();
            _writing?.Dispose();
            (_real, _copy, _writing) = (null, null, null);
        }
    }

    private SafeFileHandle Handle()
    {
        lock (_opening)
        {
            return _file.Copy is { } copy
                ? _copy ??= Opened(copy, FileAccess.Read)
                : _real ??= _file.HoldReal();
        }
    }

    private SafeFileHandle Writing(string copy)
    {
        lock (_opening)
        {
            return _writing ??= Opened(copy, FileAccess.Write);
        }
    }

    private static SafeFileHandle Opened(string copy, FileAccess access) => File.OpenHandle(copy, FileMode.Open, access, FileShare.ReadWrite | FileShare.Delete);

    public void Dispose() => Release();
}
