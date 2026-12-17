// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Caching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <summary>The built files of a mod by layer, read again once the mod's list of them changes.</summary>
/// <remarks>Members are safe to call from any thread.</remarks>
internal sealed class BuiltFiles
{
    private sealed record Listed(string Folder, FileStamp? Stamp, IReadOnlyDictionary<string, LayerFiles> Files, IReadOnlyDictionary<string, BuiltPart> Parts);

    private volatile Listed? _last;

    /// <summary>What the mod has built for the layer; none when a layer that counts whole has another run's.</summary>
    /// <param name="folder">The mod's folder.</param>
    /// <param name="layer">The layer.</param>
    public LayerFiles Of(string folder, RulesLayer layer)
    {
        var all = In(folder);
        return layer.Patching is null || (all.Parts.TryGetValue(BuiltPart.KeyOf(layer.Id), out var part) && part.Recipe == layer.Run?.Built)
            ? all.Files.GetValueOrDefault(layer.Id, LayerFiles.None)
            : LayerFiles.None;
    }

    private Listed In(string folder)
    {
        var stamp = FileStamp.Of(Path.Combine(folder, BuiltMod.Record));
        if (_last is not { } last || last.Folder != folder || last.Stamp != stamp)
        {
            var mod = new BuiltMod(folder);
            _last = last = new Listed(folder, stamp, mod.ByLayer(), mod.Parts);
        }
        return last;
    }
}
