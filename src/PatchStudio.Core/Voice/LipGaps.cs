// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Voice;

/// <summary>A voice file with no lip data, in it or beside it.</summary>
/// <param name="Plugin">The plugin whose folder it is in.</param>
/// <param name="VoiceType">The voice type whose folder it is in.</param>
/// <param name="File">The file.</param>
/// <param name="Text">The words of its line.</param>
internal sealed record LipGap(ModKey Plugin, string VoiceType, GameFile File, string Text);

/// <summary>The voice files of the load order's lines that have no lip data.</summary>
internal static class LipGaps
{
    private const string Fuz = ".fuz";
    private const string Lip = ".lip";

    /// <param name="data">The modlist.</param>
    /// <param name="spoken">The load order's dialog responses.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>One for each line and voice type whose files all lack it, by path; a damaged file is left out.</returns>
    public static IReadOnlyList<LipGap> Of(GameData data, IEnumerable<SpokenResponses> spoken, CancellationToken cancel = default)
    {
        var files = data.FilesUnder(VoiceScan.Folder).Select(f => (Path: f, Parts: f.Split('/'))).Where(f => f.Parts.Length == VoiceFiles.Depth)
            .GroupBy(f => $"{f.Parts[^3]}/{Path.GetFileNameWithoutExtension(f.Parts[^1])}", StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToLookup(f => f.Parts[^2], f => f.Path, StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
        var lines = spoken.SelectMany(r => r.Lines, (r, l) => (Plugin: r.Key.ModKey, l.FileName, l.Text))
            .DistinctBy(l => $"{l.Plugin.FileName}/{l.FileName}", StringComparer.OrdinalIgnoreCase);
        return
        [
            .. lines.AsParallel().WithCancellation(cancel)
                .SelectMany(l => files.GetValueOrDefault($"{l.Plugin.FileName}/{l.FileName}") is { } voices ? voices.Select(v => (Line: l, Voice: v.Key, Paths: v.ToList())) : [])
                .Select(v => Missing(data, v.Paths) is { } file ? new LipGap(v.Line.Plugin, v.Voice, file, v.Line.Text) : null)
                .OfType<LipGap>().AsEnumerable().OrderBy(g => g.File.Path, StringComparer.OrdinalIgnoreCase),
        ];
    }

    // the file the lip data is missing for; null when one of them has it or there is no telling
    private static GameFile? Missing(GameData data, List<string> paths)
    {
        if (paths.Exists(p => p.EndsWith(Lip, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }
        GameFile? missing = null;
        foreach (var extension in VoiceScan.Extensions)
        {
            if (paths.Find(p => p.EndsWith(extension, StringComparison.OrdinalIgnoreCase)) is not { } path || !data.TryGet(path, out var file))
            {
                continue;
            }
            if (extension == Fuz && (!Untrusted.Run(() => HasLip(data, file)).TryGet(out var has, out _) || has))
            {
                return null;
            }
            missing ??= file;
        }
        return missing;
    }

    private static bool HasLip(GameData data, GameFile file)
    {
        Span<byte> start = stackalloc byte[FuzFile.HeaderSize];
        return FuzFile.HasLip(start[..data.ReadStart(file, start)]);
    }
}
