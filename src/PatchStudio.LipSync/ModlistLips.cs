// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Export;
using PatchStudio.Core.Games;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Voice;

namespace PatchStudio.LipSync;

/// <summary>The voice files of a modlist's lines that have no lip data.</summary>
public sealed class ModlistLips
{
    private static readonly ConditionalWeakTable<GameData, Lazy<ModlistLips>> Known = [];

    // what each line says aloud, by its plugin and file name
    private readonly Lazy<Dictionary<string, string>> _words;
    private readonly ConcurrentDictionary<string, LipLayout> _layouts;
    private readonly GameData _data;

    private ModlistLips(GameData data)
    {
        (_data, _words) = (data, new(() => Words(data)));
        IReadOnlyList<LipGap> gaps;
        using (var read = new LoadOrderSpeech(data))
        {
            gaps = LipGaps.Of(data, read.Speech.Responses);
        }
        var layouts = LipLayouts.Of(data, gaps.Select(g => g.VoiceType));
        _layouts = new(layouts, StringComparer.OrdinalIgnoreCase);
        var lines = gaps.Select(g => new LipLine(g with { Text = SpokenText.WithoutTags(g.Text) }, layouts[g.VoiceType])).ToList();
        Lines = [.. lines.Where(Makeable)];
        Mods =
        [
            .. lines.GroupBy(l => l.Mod, StringComparer.OrdinalIgnoreCase)
                .Select(m => new LipMod(m.Key, m.First().IsGame, m.Count(Makeable), m.Count(l => !Makeable(l))))
                .OrderBy(m => m.IsGame).ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase),
        ];
    }

    /// <summary>The mods they are in, by name, the game's own folder last.</summary>
    public IReadOnlyList<LipMod> Mods { get; }

    /// <summary>Those lip data can be made for.</summary>
    internal IReadOnlyList<LipLine> Lines { get; }

    /// <summary>Whether lip data can be made for a game.</summary>
    public static bool Makes(GameRelease release) => KnownGames.For(release).VoiceLines.HasLipFormat;

    /// <summary>Reads them once for the data.</summary>
    /// <remarks>Reads every plugin and the start of every voice file the first time; not for the UI thread.</remarks>
    public static ModlistLips Of(GameData data) => Known.GetValue(data, static d => new(() => new(d))).Value;

    /// <summary>The voice files the project's own layers made that lip data can be made for.</summary>
    /// <remarks>Reads every plugin the first time there are any.</remarks>
    internal IReadOnlyList<LipLine> Own(ProjectSession open, IReadOnlyDictionary<string, BuiltPart> parts)
    {
        var enabled = open.Project.Enabled(open.LayerOrder).Select(l => l.Id).ToHashSet(StringComparer.Ordinal);
        var files = parts.Where(p => enabled.Contains(p.Value.Layer) && !p.Key.StartsWith(LipLine.Prefix, StringComparison.OrdinalIgnoreCase)).SelectMany(p => p.Value.Files.Keys)
            .Where(f => VoiceScan.Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase)).Select(f => (Path: f, Parts: f.Split('/')))
            .Where(f => f.Parts.Length == VoiceFiles.Depth && File.Exists(Path.Combine(open.BuiltFolder!, f.Path))).ToList();
        foreach (var (voice, layout) in LipLayouts.Of(_data, files.Select(f => f.Parts[^2]).Where(v => !_layouts.ContainsKey(v))))
        {
            _layouts[voice] = layout;
        }
        var mod = new DataLayer(DataLayerKind.Mod, open.BuiltFolder ?? "", null, IdentityMap.Instance);
        return
        [
            .. files.Where(f => _words.Value.ContainsKey(KeyOf(f.Parts[^3], Path.GetFileNameWithoutExtension(f.Path))))
                .Select(f => new LipLine(
                    new(ModKey.FromFileName(f.Parts[^3]), f.Parts[^2], new(f.Path, new DataFile(f.Path, mod, f.Path)), _words.Value[KeyOf(f.Parts[^3], Path.GetFileNameWithoutExtension(f.Path))]),
                    _layouts[f.Parts[^2]], IsOwn: true))
                .Where(Makeable).OrderBy(l => l.Gap.File.Path, StringComparer.OrdinalIgnoreCase),
        ];
    }

    private static Dictionary<string, string> Words(GameData data)
    {
        using var read = new LoadOrderSpeech(data);
        return read.Speech.Responses.SelectMany(r => r.Lines, (r, l) => (Key: KeyOf(r.Key.ModKey.FileName, l.FileName), l.Text))
            .DistinctBy(l => l.Key, StringComparer.OrdinalIgnoreCase).ToDictionary(l => l.Key, l => SpokenText.Words(l.Text), StringComparer.OrdinalIgnoreCase);
    }

    private static string KeyOf(string plugin, string file) => $"{plugin}/{file}";

    private static bool Makeable(LipLine line) => line.Layout != LipLayout.Other && SpokenText.Says(line.Gap.Text);
}
