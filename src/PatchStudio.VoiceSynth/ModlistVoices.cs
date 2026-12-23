// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using PatchStudio.Core.Voice;

namespace PatchStudio.VoiceSynth;

/// <summary>The lines of a modlist that no voice type has a sound file for, and who can say them.</summary>
public sealed class ModlistVoices
{
    private static readonly ConditionalWeakTable<GameData, Lazy<ModlistVoices>> Known = [];

    private ModlistVoices(RecordResolver records)
    {
        var data = records.Data;
        using var read = new LoadOrderSpeech(data);
        Cast = VoiceCast.Of(read.Speech);
        Lines =
        [
            .. SilentLines.Of(data, read, read.Speech.Responses, records.ReferencesAsync().GetAwaiter().GetResult()).Lines
                .Select(l => l with { Text = SpokenText.Words(l.Text) }).Where(l => SpokenText.Says(l.Text))
                .DistinctBy(l => $"{l.Line.Plugin.FileName}/{l.Line.FileName}", StringComparer.OrdinalIgnoreCase),
        ];
        var game = Implicits.Get(data.Source.Release).Listings.ToHashSet();
        Plugins = [.. Lines.GroupBy(l => l.Line.Plugin).Select(p => new SilentPlugin(p.Key, p.Count(), p.Count(l => l.Line.VoiceTypes.All(IsPlayer)), game.Contains(p.Key)))];
    }

    /// <summary>The plugins they are of, by name.</summary>
    public IReadOnlyList<SilentPlugin> Plugins { get; }

    internal IReadOnlyList<SilentLine> Lines { get; }

    internal IReadOnlyDictionary<string, VoiceRole> Cast { get; }

    /// <summary>Whether voice files can be made for a game.</summary>
    public static bool Makes(GameRelease release) => release.ToCategory() == GameCategory.Fallout4;

    /// <summary>Reads them once for the modlist.</summary>
    /// <remarks>Reads every plugin the first time; not for the UI thread.</remarks>
    public static ModlistVoices Of(RecordResolver records)
    {
        ArgumentNullException.ThrowIfNull(records);
        return Known.GetValue(records.Data, _ => new(() => new(records))).Value;
    }

    internal bool IsPlayer(string voiceType) => Cast.TryGetValue(voiceType, out var role) && role.IsPlayer;

    internal bool IsFemale(string voiceType) => Cast.TryGetValue(voiceType, out var role) && role.Female;
}
