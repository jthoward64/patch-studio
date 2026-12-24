// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Core.Logging;

namespace PatchStudio.Core.Patching;

/// <summary>The modlist as one patcher sees it, logging the files it reads and looks for under the patcher's category and keeping which.</summary>
internal sealed class PatcherFiles(IModlistContext modlist, ILogger log) : ForwardedModlist(modlist)
{
    /// <summary>Every file the patcher has read or looked for, and every folder it has listed.</summary>
    public FileReads Read { get; } = new();

    public override bool FileExists(string path)
    {
        Read.File(path);
        var exists = Inner.FileExists(path);
        log.FileChecked(path, exists);
        return exists;
    }

    public override Stream? OpenFile(string path)
    {
        Read.File(path);
        var opened = Inner.OpenFile(path);
        if (opened is null)
        {
            log.FileMissing(path);
        }
        else
        {
            log.FileRead(path);
        }
        return opened;
    }

    public override string? ModOf(string path)
    {
        Read.File(path);
        return Inner.ModOf(path);
    }

    public override uint? Checksum(string path)
    {
        Read.File(path);
        return Inner.Checksum(path);
    }

    public override Version? FileVersion(string path)
    {
        Read.File(path);
        return Inner.FileVersion(path);
    }

    public override bool IsLoose(string path)
    {
        Read.File(path);
        return Inner.IsLoose(path);
    }

    public override bool IsPicked(string path)
    {
        Read.File(path);
        return Inner.IsPicked(path);
    }

    public override float? MeshFloat(string mesh, string name)
    {
        Read.File(mesh);
        return Inner.MeshFloat(mesh, name);
    }

    public override InstalledFile? Installed(string path)
    {
        Read.File(path);
        return Inner.Installed(path);
    }

    public override IEnumerable<string> FilesUnder(string folder, bool nested = true)
    {
        Read.Listing(folder, nested);
        log.FilesListed(folder);
        return Inner.FilesUnder(folder, nested);
    }
}

/// <summary>Files read or looked for, absent ones among them, and folders listed.</summary>
internal sealed class FileReads
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> _files = new(StringComparer.OrdinalIgnoreCase);
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> _listings = new(StringComparer.OrdinalIgnoreCase);

    public IEnumerable<string> Files => _files.Keys;

    public IEnumerable<string> Listings => _listings.Keys;

    public void File(string path) => _files.TryAdd(Modlists.DataPath.Normalize(path), 0);

    public void Listing(string folder, bool nested) => _listings.TryAdd(InputFingerprints.ListingOf(Modlists.DataPath.Normalize(folder), nested), 0);
}
