// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Voice;

/// <summary>Who has a voice type.</summary>
/// <param name="Name">Its editor ID, the name of its folder.</param>
/// <param name="Female">Whether most of them are women; the voice type's own word for it with nobody to go by.</param>
/// <param name="Race">The race most of them are of; null with nobody to go by.</param>
/// <param name="Speakers">How many actors have it themselves, not from a template.</param>
/// <param name="IsPlayer">Whether the player speaks with it.</param>
internal sealed record VoiceRole(string Name, bool Female, FormKey? Race, int Speakers, bool IsPlayer);

/// <summary>Who has each voice type of a load order.</summary>
internal static class VoiceCast
{
    /// <returns>By the voice type's editor ID, in any case.</returns>
    public static IReadOnlyDictionary<string, VoiceRole> Of(Speech speech)
    {
        var women = Of(speech, SpokenTest.Sex).Where(g => g.Index == 1).SelectMany(g => g.Speakers).ToHashSet();
        var races = Of(speech, SpokenTest.Race).SelectMany(g => g.Speakers, (g, s) => (Speaker: s, g.Target)).DistinctBy(s => s.Speaker).ToDictionary(s => s.Speaker, s => s.Target);
        var having = speech.Speakers.Where(s => races.ContainsKey(s.Key)).SelectMany(s => s.Value.Distinct(), (s, v) => (Voice: v, Speaker: s.Key)).ToLookup(s => s.Voice, s => s.Speaker);
        var players = speech.Players.SelectMany(p => speech.Speakers.GetValueOrDefault(p) ?? []).ToHashSet();
        return speech.Voices.GroupBy(v => v.EditorId, StringComparer.OrdinalIgnoreCase).ToDictionary(
            g => g.Key,
            g =>
            {
                List<FormKey> theirs = [.. g.SelectMany(v => having[v.Key])];
                return new VoiceRole(
                    g.Key,
                    theirs.Count > 0 ? theirs.Count(women.Contains) * 2 > theirs.Count : g.Any(v => v.Female),
                    theirs.Count > 0 ? theirs.CountBy(s => races[s]).OrderByDescending(r => r.Value).ThenBy(r => r.Key.ToString(), StringComparer.Ordinal).First().Key : null,
                    theirs.Count,
                    g.Any(v => players.Contains(v.Key)));
            },
            StringComparer.OrdinalIgnoreCase);
    }

    private static IEnumerable<(FormKey Target, int Index, IReadOnlyList<FormKey> Speakers)> Of(Speech speech, SpokenTest test) =>
        speech.Groups.Where(g => g.Key.Test == test).Select(g => (g.Key.Target, g.Key.Index, g.Value));
}
