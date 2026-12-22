// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Voice;

/// <summary>Who can say a line, as bits of a <see cref="VoiceUniverse"/>, or nothing known about who can.</summary>
internal sealed class VoiceSet
{
    private readonly ulong[]? _words;

    public VoiceSet(ulong[] words) => _words = words;

    private VoiceSet()
    {
    }

    /// <summary>Nothing known: whoever speaks by default.</summary>
    public static VoiceSet Any { get; } = new();

    public bool IsAny => _words is null;

    public ReadOnlySpan<ulong> Words => _words;

    public VoiceSet And(VoiceSet other)
    {
        if (other._words is not { } theirs)
        {
            return this;
        }
        if (_words is not { } ours)
        {
            return other;
        }
        var both = new ulong[ours.Length];
        for (var i = 0; i < both.Length; i++)
        {
            both[i] = ours[i] & theirs[i];
        }
        return new(both);
    }

    public VoiceSet Or(VoiceSet other)
    {
        if (_words is not { } ours || other._words is not { } theirs)
        {
            return Any;
        }
        var either = new ulong[ours.Length];
        for (var i = 0; i < either.Length; i++)
        {
            either[i] = ours[i] | theirs[i];
        }
        return new(either);
    }

    /// <summary>This set, which is not <see cref="Any"/>, without another that is not either.</summary>
    public VoiceSet Without(VoiceSet other)
    {
        var ours = Words;
        var theirs = other.Words;
        var left = new ulong[ours.Length];
        for (var i = 0; i < left.Length; i++)
        {
            left[i] = ours[i] & ~theirs[i];
        }
        return new(left);
    }
}
