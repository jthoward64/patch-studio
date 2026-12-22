// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Mutagen.Bethesda;
using PatchStudio.Core.Games;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Voice;

namespace PatchStudio.LipSync;

/// <summary>The voice files of a modlist's lines that have no lip data.</summary>
public sealed partial class ModlistLips
{
    private static readonly ConditionalWeakTable<GameData, Lazy<ModlistLips>> Known = [];

    private ModlistLips(GameData data)
    {
        IReadOnlyList<LipGap> gaps;
        using (var read = new LoadOrderSpeech(data))
        {
            gaps = LipGaps.Of(data, read.Speech.Responses);
        }
        var layouts = LipLayouts.Of(data, gaps.Select(g => g.VoiceType));
        var lines = gaps.Select(g => new LipLine(g with { Text = Tags().Replace(g.Text, "").Trim() }, layouts[g.VoiceType])).ToList();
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

    private static bool Makeable(LipLine line) => line.Layout != LipLayout.Other && line.Gap.Text.Any(char.IsLetterOrDigit);

    // names the game puts in, which no voice file says
    [GeneratedRegex("<[^<>]*>")]
    private static partial Regex Tags();
}
