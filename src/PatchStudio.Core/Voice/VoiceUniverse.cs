// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Voice;

/// <summary>A bit for every speaker in each of its voice types, and one more per voice type for anyone else of that voice.</summary>
internal sealed class VoiceUniverse
{
    private readonly Dictionary<FormKey, int> _voices = [];
    private readonly Dictionary<FormKey, int[]> _speakers = [];

    // voice i owns the bits from _starts[i] up to _starts[i + 1], the last of them anyone else's
    private readonly int[] _starts;
    private readonly int[] _voiceAt;
    private readonly ulong[] _known;

    public VoiceUniverse(IReadOnlyList<FormKey> voices, IReadOnlyDictionary<FormKey, IReadOnlyList<FormKey>> speakers)
    {
        for (var i = 0; i < voices.Count; i++)
        {
            _voices[voices[i]] = i;
        }
        var of = new List<FormKey>[voices.Count];
        foreach (var (speaker, theirs) in speakers)
        {
            foreach (var voice in theirs.Distinct())
            {
                if (_voices.TryGetValue(voice, out var index))
                {
                    (of[index] ??= []).Add(speaker);
                }
            }
        }
        _starts = new int[voices.Count + 1];
        var bits = new Dictionary<FormKey, List<int>>();
        var at = 0;
        for (var i = 0; i < voices.Count; i++)
        {
            _starts[i] = at;
            foreach (var speaker in of[i] ?? [])
            {
                if (!bits.TryGetValue(speaker, out var list))
                {
                    bits[speaker] = list = [];
                }
                list.Add(at++);
            }
            at++;
        }
        _starts[^1] = at;
        _voiceAt = new int[at];
        _known = new ulong[(at + 63) / 64];
        for (var i = 0; i < voices.Count; i++)
        {
            for (var bit = _starts[i]; bit < _starts[i + 1]; bit++)
            {
                _voiceAt[bit] = i;
                if (bit < _starts[i + 1] - 1)
                {
                    Set(_known, bit);
                }
            }
        }
        foreach (var speaker in speakers.Keys)
        {
            _speakers[speaker] = bits.TryGetValue(speaker, out var list) ? [.. list] : [];
        }
    }

    public VoiceSet None => new(new ulong[_known.Length]);

    public bool IsSpeaker(FormKey record) => _speakers.ContainsKey(record);

    public int? Voice(FormKey record) => _voices.TryGetValue(record, out var index) ? index : null;

    /// <summary>The speakers named, in every voice type each has; a record that is no speaker adds nobody.</summary>
    public VoiceSet Speakers(IEnumerable<FormKey> speakers)
    {
        var words = new ulong[_known.Length];
        foreach (var speaker in speakers)
        {
            foreach (var bit in _speakers.GetValueOrDefault(speaker) ?? [])
            {
                Set(words, bit);
            }
        }
        return new(words);
    }

    /// <summary>Everyone of the voice types, known as a speaker or not.</summary>
    public VoiceSet Whole(IEnumerable<int> voices)
    {
        var words = new ulong[_known.Length];
        foreach (var voice in voices)
        {
            for (var bit = _starts[voice]; bit < _starts[voice + 1]; bit++)
            {
                Set(words, bit);
            }
        }
        return new(words);
    }

    /// <summary>Every known speaker, in those voice types only when some are given.</summary>
    public VoiceSet Known(IReadOnlySet<int>? voices = null)
    {
        var words = (ulong[])_known.Clone();
        for (var voice = 0; voices is not null && voice < _starts.Length - 1; voice++)
        {
            for (var bit = _starts[voice]; !voices.Contains(voice) && bit < _starts[voice + 1]; bit++)
            {
                words[bit >> 6] &= ~(1UL << (bit & 63));
            }
        }
        return new(words);
    }

    /// <summary>The voice types anyone of the set has, in order.</summary>
    public IReadOnlyList<int> Voices(VoiceSet set)
    {
        var found = new List<int>();
        var words = set.Words;
        for (var bit = Next(words, 0); bit >= 0; bit = Next(words, _starts[_voiceAt[bit] + 1]))
        {
            found.Add(_voiceAt[bit]);
        }
        return found;
    }

    private static void Set(ulong[] words, int bit) => words[bit >> 6] |= 1UL << (bit & 63);

    private static int Next(ReadOnlySpan<ulong> words, int from)
    {
        for (var word = from >> 6; word < words.Length; word++)
        {
            var left = word == from >> 6 ? words[word] & (ulong.MaxValue << (from & 63)) : words[word];
            if (left != 0)
            {
                return (word << 6) + BitOperations.TrailingZeroCount(left);
            }
        }
        return -1;
    }
}
