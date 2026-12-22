// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Voice;

/// <summary>What the lip data of each voice type is to hold, as the files its speakers have tell.</summary>
internal static class LipLayouts
{
    private const string Fuz = ".fuz";
    private const string Lip = ".lip";

    /// <param name="data">The modlist.</param>
    /// <param name="voiceTypes">The voice types' folders.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>Each one's; <see cref="LipLayout.Other"/> also where the game itself leaves every file without, as for animals, and
    /// <see cref="LipLayout.Sounds"/> for a mod's own voice type with nothing to go by.</returns>
    public static IReadOnlyDictionary<string, LipLayout> Of(GameData data, IEnumerable<string> voiceTypes, CancellationToken cancel = default)
    {
        var files = data.FilesUnder(VoiceScan.Folder).Select(f => (Path: f, Parts: f.Split('/'))).Where(f => f.Parts.Length == VoiceFiles.Depth)
            .ToLookup(f => f.Parts[^2], f => (f.Path, Plugin: f.Parts[^3]), StringComparer.OrdinalIgnoreCase);
        var game = Implicits.Get(data.Source.Release).BaseMasters.Select(m => m.FileName.String).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return voiceTypes.Distinct(StringComparer.OrdinalIgnoreCase).AsParallel().WithCancellation(cancel)
            .Select(v => (v, Layout: LayoutOf(data, files[v], game))).ToDictionary(v => v.v, v => v.Layout, StringComparer.OrdinalIgnoreCase);
    }

    private static LipLayout LayoutOf(GameData data, IEnumerable<(string Path, string Plugin)> files, HashSet<string> game)
    {
        LipLayout? found = null;
        var theirs = false;
        foreach (var (path, plugin) in files)
        {
            theirs |= game.Contains(plugin);
            var layout = Untrusted.Run(() => LayoutOf(data, path)).TryGet(out var read, out _) ? read : null;
            // the head has a mouth for them, whatever else its speakers have
            if (layout is LipLayout.Sounds)
            {
                return LipLayout.Sounds;
            }
            if (layout is LipLayout.Shapes || found is null)
            {
                found = layout;
            }
        }
        return found ?? (theirs ? LipLayout.Other : LipLayout.Sounds);
    }

    // null for a file without lip data
    private static LipLayout? LayoutOf(GameData data, string path)
    {
        var fuz = path.EndsWith(Fuz, StringComparison.OrdinalIgnoreCase);
        if ((!fuz && !path.EndsWith(Lip, StringComparison.OrdinalIgnoreCase)) || !data.TryGet(path, out var file))
        {
            return null;
        }
        Span<byte> start = stackalloc byte[FuzFile.HeaderSize + LipFile.HeaderSize];
        var read = start[..data.ReadStart(file, start)];
        return !fuz ? LipFile.LayoutOf(read) : FuzFile.HasLip(read) ? LipFile.LayoutOf(read[FuzFile.HeaderSize..]) : null;
    }
}
