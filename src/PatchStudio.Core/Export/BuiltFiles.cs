// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Caching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <summary>The built files of a mod by layer, read again once the mod's list of them changes.</summary>
/// <remarks>Members are safe to call from any thread.</remarks>
internal sealed class BuiltFiles
{
    private sealed record Listed(string Folder, FileStamp? Stamp, IReadOnlyDictionary<string, LayerFiles> Files);

    private volatile Listed? _last;

    /// <param name="folder">The mod's folder.</param>
    public IReadOnlyDictionary<string, LayerFiles> In(string folder)
    {
        var stamp = FileStamp.Of(Path.Combine(folder, BuiltMod.Record));
        if (_last is not { } last || last.Folder != folder || last.Stamp != stamp)
        {
            _last = last = new Listed(folder, stamp, new BuiltMod(folder).ByLayer());
        }
        return last.Files;
    }
}
