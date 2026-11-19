// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Patching;

/// <summary>The modlist as one patcher sees it, logging the files it reads and looks for under the patcher's category.</summary>
internal sealed class PatcherFiles(IModlistContext modlist, ILogger log) : ForwardedModlist(modlist)
{
    public override bool FileExists(string path)
    {
        var exists = Inner.FileExists(path);
        log.FileChecked(path, exists);
        return exists;
    }

    public override Stream? OpenFile(string path)
    {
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

    public override IEnumerable<string> FilesUnder(string folder)
    {
        log.FilesListed(folder);
        return Inner.FilesUnder(folder);
    }
}
