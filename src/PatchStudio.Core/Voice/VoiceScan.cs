// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Games;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Voice;

/// <summary>The spoken lines of the load order that lack a sound file.</summary>
internal static class VoiceScan
{
    /// <summary>The folder every voice file is under.</summary>
    public const string Folder = "sound/voice";

    // the game plays any of them
    public static readonly string[] Extensions = [".fuz", ".xwm", ".wav"];

    /// <param name="data">The modlist.</param>
    /// <param name="references">The load order's placed references, for the actors quests name by reference.</param>
    /// <param name="cancel">Stops the scan.</param>
    public static VoiceReading Of(GameData data, Func<ReferenceIndex> references, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(references);
        using var read = new LoadOrderSpeech(data);
        List<SpokenResponses> spoken = [.. read.Speech.Responses];
        var silent = SilentLines.Of(data, read, spoken, references(), cancel);
        return new(
            [.. silent.Lines.Select(l => l.Line)],
            silent.Partly,
            KnownGames.For(data.Source.Release).VoiceLines.HasLipFormat ? LipGaps.Of(data, spoken, cancel).CountBy(g => g.Plugin).ToDictionary() : [],
            silent.Total, silent.Unsolved, read.Unreadable, read.Speech.Looping);
    }
}
