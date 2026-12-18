// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Win32.SafeHandles;

namespace PatchStudio.VirtualFolder;

/// <summary>A file or folder of a virtual folder. It stays the same one when renamed, and keeps its content for who has it open when deleted.</summary>
public sealed class Entry
{
    private readonly Lock _copying = new();
    // the copy that holds the file's content once it is changed
    private volatile string? _copy;
    private DateTime? _written;
    // the real file's handle every open of it shares, and how many opens hold it
    private SafeFileHandle? _real;
    private int _holders;

    internal Entry(long id, string name, Entry? parent, FolderFile? file, bool folder, bool original)
    {
        (Id, Name, Parent, Real) = (id, name, parent, file?.Real);
        _written = file?.Written?.ToUniversalTime();
        (Home, HomeName) = original ? (parent, name) : (null, null);
        Children = folder ? [with(StringComparer.OrdinalIgnoreCase)] : null;
    }

    /// <summary>Its number, which no other entry of the virtual folder ever has.</summary>
    public long Id { get; }

    public string Name { get; internal set; }

    /// <summary>The folder it is in; null for the top folder and for an entry deleted.</summary>
    public Entry? Parent { get; internal set; }

    public bool IsFolder => Children is not null;

    // whether its content on disk was read, or the folder listed
    internal bool Seen { get; set; }

    // the file on disk the virtual folder started with, never written to
    internal string? Real { get; }

    internal string? Copy => _copy;

    // where the virtual folder started with it; null for one made since, and for the top folder
    internal Entry? Home { get; }

    internal string? HomeName { get; }

    internal Dictionary<string, Entry>? Children { get; }

    /// <summary>A file's size and last write time, those of the file it points at when the one on disk is a link; null when that is gone.</summary>
    public (long Size, DateTime Written)? Stamp()
    {
        lock (_copying)
        {
            var info = new FileInfo(Copy ?? Real!);
            info = info.LinkTarget is null ? info : info.ResolveLinkTarget(returnFinalTarget: true) as FileInfo ?? info;
            return info.Exists ? (info.Length, _written ?? info.LastWriteTimeUtc) : null;
        }
    }

    /// <summary>Sets a file's last write time, which does not count as writing to it.</summary>
    public void SetWritten(DateTime time)
    {
        lock (_copying)
        {
            _written = time.ToUniversalTime();
        }
    }

    // one handle on the real file for all its opens at once
    internal SafeFileHandle HoldReal()
    {
        lock (_copying)
        {
            _real ??= File.OpenHandle(Real!, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            _holders++;
            return _real;
        }
    }

    internal void LetGoReal()
    {
        lock (_copying)
        {
            if (--_holders == 0)
            {
                _real!.Dispose();
                _real = null;
            }
        }
    }

    /// <summary>What is behind a file now.</summary>
    internal FolderFile Now()
    {
        lock (_copying)
        {
            return new FolderFile(Copy ?? Real!, _written);
        }
    }

    // the file's copy, made in the folder the first time; an empty one when its content is not wanted
    internal string Change(string copies, bool keepContent)
    {
        lock (_copying)
        {
            _written = null;
            if (_copy is { } made)
            {
                return made;
            }
            var copy = Path.Combine(copies, Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (keepContent && Real is { } real)
            {
                Seen = true;
                File.Copy(real, copy, overwrite: true);
                // the copy took over the real file's permissions, which may not let it be written
                if (OperatingSystem.IsWindows())
                {
                    File.SetAttributes(copy, FileAttributes.Normal);
                }
                else
                {
                    File.SetUnixFileMode(copy, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                }
            }
            else
            {
                File.Create(copy).Dispose();
            }
            return _copy = copy;
        }
    }
}
