// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Core.Voice;

namespace PatchStudio.VoiceSynth;

/// <param name="Voice">The voice.</param>
/// <param name="IsOwn">Whether it is the voice type's own, not one in its place.</param>
public sealed record SuggestedVoice(SynthVoice Voice, bool IsOwn);

/// <summary>Which installed voice fits each voice type.</summary>
public sealed partial class VoiceSuggestions
{
    private static readonly HashSet<string> Sexes = new(["female", "male"], StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> Empty = new(["npcf", "npcm", "npc", "voice"], StringComparer.OrdinalIgnoreCase);

    private readonly ModlistVoices _modlist;
    private readonly List<(SynthVoice Voice, HashSet<string> Words)> _voices;

    // the game's voice types that have an installed voice of their own, those most actors have first
    private readonly List<(VoiceRole Role, SynthVoice Voice)> _known;

    /// <param name="modlist">The modlist.</param>
    /// <param name="installed">The voices installed.</param>
    public VoiceSuggestions(ModlistVoices modlist, IReadOnlyList<SynthVoice> installed)
    {
        ArgumentNullException.ThrowIfNull(modlist);
        ArgumentNullException.ThrowIfNull(installed);
        _modlist = modlist;
        _voices = [.. installed.Select(v => (v, Words(v.Name))).Where(v => v.Item2.Count > 0)];
        _known =
        [
            .. modlist.Cast.Values.Select(r => (r, Own(r))).Where(r => r.Item2 is not null).Select(r => (r.r, r.Item2!))
                .OrderByDescending(r => r.r.Speakers).ThenBy(r => r.r.Name, StringComparer.OrdinalIgnoreCase),
        ];
    }

    /// <summary>The voice for lines many voice types can say; null when none fits.</summary>
    public SynthVoice? Shared(bool female)
    {
        var (role, voice) = _known.Find(k => k.Role.Female == female && !k.Role.IsPlayer);
        return role is null ? null : voice;
    }

    /// <summary>The voice for a voice type: its own, or one of the same sex, and the same race if there is one; null when none fits.</summary>
    public SuggestedVoice? For(string voiceType)
    {
        if (!_modlist.Cast.TryGetValue(voiceType, out var role))
        {
            return null;
        }
        if (Own(role) is { } own)
        {
            // one man or woman's voice type, or one by the same name
            return new(own, role.IsPlayer || Person().IsMatch(role.Name) || Words(own.Name).SetEquals(Words(role.Name)));
        }
        var alike = _known.Where(k => k.Role.Female == role.Female && !k.Role.IsPlayer).ToList();
        return alike.Where(k => k.Role.Race == role.Race).Concat(alike).Select(k => new SuggestedVoice(k.Voice, false)).FirstOrDefault();
    }

    private SynthVoice? Own(VoiceRole role)
    {
        var words = Words(role.Name);
        // the player's two voice types have the names of the couple the game begins with
        if (role.IsPlayer && _voices.Find(v => v.Words.SetEquals([role.Female ? "nora" : "nate"])).Voice is { } player)
        {
            return player;
        }
        return _voices.Where(v => v.Words.IsSubsetOf(words) && v.Words.Any(w => !Sexes.Contains(w)))
            .OrderByDescending(v => v.Words.SetEquals(words)).ThenByDescending(v => v.Words.Where(w => !Sexes.Contains(w)).Sum(w => w.Length)).Select(v => v.Voice).FirstOrDefault();
    }

    // but for those saying where a voice type is from
    internal static HashSet<string> Words(string name) =>
        Parts().Matches(From().Replace(name, "")).Select(m => m.Value).Where(w => !Empty.Contains(w)).ToHashSet(StringComparer.OrdinalIgnoreCase);

    [GeneratedRegex("NPC[FM]")]
    private static partial Regex Person();

    [GeneratedRegex(@"^DLC\d+_?")]
    private static partial Regex From();

    [GeneratedRegex(@"[A-Z]+(?![a-z])|[A-Z]?[a-z]+|\d+")]
    private static partial Regex Parts();
}
