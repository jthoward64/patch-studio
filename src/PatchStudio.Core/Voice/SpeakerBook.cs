// SPDX-FileCopyrightText: 2022-2023 nickp
// SPDX-FileCopyrightText: 2022-2025 Justin Swanson
// SPDX-FileCopyrightText: 2025-2026 Elscrux
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only
// Ported from https://github.com/Mutagen-Modding/Mutagen 0188012c607ce8bb283d2704400d37737f089134: Mutagen.Bethesda.Skyrim/Records/Assets/VoiceType/VoiceTypeAssetLookup.cs

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Voice;

/// <summary>What a record has itself, or with none of its own the records it takes it from; null for a record that is no actor or leveled list.</summary>
internal delegate (IReadOnlyList<FormKey>? Own, IReadOnlyList<FormKey> From)? SpawnRead(FormKey record);

/// <summary>Speakers with the voice types each can have, and who meets each test, as a game's reader fills it.</summary>
internal sealed class SpeakerBook
{
    private readonly Dictionary<FormKey, IReadOnlyList<FormKey>> _speakers = [];
    private readonly Dictionary<(SpokenTest Test, FormKey Target, int Index), List<FormKey>> _groups = [];
    private readonly HashSet<FormKey> _looping = [];

    public IReadOnlyDictionary<FormKey, IReadOnlyList<FormKey>> Speakers => _speakers;

    public IReadOnlyDictionary<(SpokenTest Test, FormKey Target, int Index), IReadOnlyList<FormKey>> Groups =>
        _groups.ToDictionary(g => g.Key, g => (IReadOnlyList<FormKey>)g.Value);

    /// <summary>Records that reach themselves through templates and entries.</summary>
    public IReadOnlyList<FormKey> Looping => [.. _looping];

    /// <summary>Has a speaker meet a test.</summary>
    public void Add(SpokenTest test, FormKey target, int index, FormKey speaker)
    {
        if (!_groups.TryGetValue((test, target, index), out var group))
        {
            _groups[(test, target, index)] = group = [];
        }
        group.Add(speaker);
    }

    /// <summary>Gives a speaker its voice types outright.</summary>
    public void Voiced(FormKey speaker, IReadOnlyList<FormKey> voices) => _speakers[speaker] = voices;

    /// <summary>Works out and keeps the voice types an actor or leveled list can have.</summary>
    public IReadOnlyList<FormKey> Voices(FormKey spawn, SpawnRead read) => Follow(spawn, spawn, read, [], _speakers);

    /// <summary>What an actor has, or what it takes it from has, or everything a leveled list's entries have.</summary>
    /// <param name="spawn">The actor or leveled list.</param>
    /// <param name="read">Reads one record.</param>
    /// <param name="found">Where to keep and look up what each record was found to have.</param>
    public IReadOnlyList<FormKey> Follow(FormKey spawn, SpawnRead read, Dictionary<FormKey, IReadOnlyList<FormKey>> found) => Follow(spawn, spawn, read, [], found);

    private IReadOnlyList<FormKey> Follow(FormKey spawn, FormKey from, SpawnRead read, HashSet<FormKey> walked, Dictionary<FormKey, IReadOnlyList<FormKey>> found)
    {
        if (found.TryGetValue(spawn, out var known))
        {
            return known;
        }
        if (!walked.Add(spawn))
        {
            _ = _looping.Add(from);
            return [];
        }
        var has = read(spawn) is not { } record ? []
            : record.Own ?? [.. record.From.Where(k => !k.IsNull).Distinct().SelectMany(k => Follow(k, spawn, read, walked, found)).Distinct()];
        _ = walked.Remove(spawn);
        found[spawn] = has;
        return has;
    }
}
