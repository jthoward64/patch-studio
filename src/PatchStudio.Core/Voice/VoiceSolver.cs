// SPDX-FileCopyrightText: 2022-2023 nickp
// SPDX-FileCopyrightText: 2022-2025 Justin Swanson
// SPDX-FileCopyrightText: 2025-2026 Elscrux
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only
// Ported from https://github.com/Mutagen-Modding/Mutagen 0188012c607ce8bb283d2704400d37737f089134: Mutagen.Bethesda.Skyrim/Records/Assets/VoiceType/VoiceTypeAssetLookup.cs
// Ported from https://github.com/Mutagen-Modding/Mutagen 0188012c607ce8bb283d2704400d37737f089134: Mutagen.Bethesda.Skyrim/Records/Assets/VoiceType/VoiceContainer.cs
// Ported from https://github.com/Mutagen-Modding/Mutagen 0188012c607ce8bb283d2704400d37737f089134: Mutagen.Bethesda.Skyrim/Records/Assets/VoiceType/VoiceContainerExtension.cs

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Voice;

/// <summary>Which voice types can say a dialog responses record's lines, from its speaker, its scene, its conditions and its quest's.</summary>
internal sealed class VoiceSolver
{
    // aliases and conditions followed into one another
    private const int Deepest = 16;

    private readonly Speech _speech;
    private readonly IReadOnlyDictionary<ModKey, IReadOnlyList<ModKey>> _masters;
    private readonly Func<FormKey, FormKey?> _placed;
    private readonly VoiceUniverse _universe;
    private readonly VoiceSet _known;
    private readonly Dictionary<FormKey, SpokenQuest?> _quests = [];
    private readonly Dictionary<(FormKey Quest, ModKey Plugin), VoiceSet> _questVoices = [];
    private readonly Dictionary<ModKey, (IReadOnlyList<string> Names, VoiceSet Known)> _defaults = [];

    /// <param name="speech">The load order's speakers and lines.</param>
    /// <param name="masters">Each plugin's masters.</param>
    /// <param name="placed">The base object of a placed reference; null for a record that is none.</param>
    public VoiceSolver(Speech speech, IReadOnlyDictionary<ModKey, IReadOnlyList<ModKey>> masters, Func<FormKey, FormKey?> placed)
    {
        (_speech, _masters, _placed) = (speech, masters, placed);
        _universe = new([.. speech.Voices.Select(v => v.Key)], speech.Speakers);
        _known = _universe.Known();
    }

    /// <returns>The editor IDs of the voice types that can say the record's lines.</returns>
    public IReadOnlyList<string> Voices(SpokenResponses responses)
    {
        if (responses.UsesShared || Quest(responses.Quest) is not { Exported: true } quest
            || (responses.Shared && !_speech.SharedUsers.ContainsKey(responses.Key)))
        {
            return [];
        }
        var plugin = responses.Topic.ModKey;
        var said = Said(responses, quest, plugin);
        if (responses.SceneAlias is null || quest.InScenes)
        {
            if (!_questVoices.TryGetValue((responses.Quest, plugin), out var questVoices))
            {
                _questVoices[(responses.Quest, plugin)] = questVoices = Conditions(quest.Conditions, quest, plugin, 0);
            }
            said = said.And(questVoices);
        }
        if (responses.Shared)
        {
            said = said.And(Users(responses.Key, plugin));
        }
        // voice types of one editor ID share a folder
        return said.IsAny ? Defaults(plugin).Names : [.. _universe.Voices(said).Select(v => _speech.Voices[v].EditorId).Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    private SpokenQuest? Quest(FormKey key)
    {
        if (!_quests.TryGetValue(key, out var quest))
        {
            _quests[key] = quest = _speech.Quest(key);
        }
        return quest;
    }

    private VoiceSet Said(SpokenResponses responses, SpokenQuest quest, ModKey plugin)
    {
        if (responses.Speaker is { } speaker)
        {
            return _universe.Speakers([speaker]);
        }
        var said = responses.SceneAlias is { } alias ? Alias(quest, alias, plugin, 0) : VoiceSet.Any;
        return responses.Conditions.Count == 0 ? said : said.And(Conditions(responses.Conditions, quest, plugin, 0));
    }

    // whoever any record using a shared record's lines lets speak
    private VoiceSet Users(FormKey shared, ModKey plugin)
    {
        VoiceSet? users = null;
        foreach (var key in _speech.SharedUsers[shared])
        {
            if (_speech.Find(key) is { } user && Quest(user.Quest) is { } quest)
            {
                var theirs = Conditions(user.Conditions, quest, plugin, 0);
                users = users is null ? theirs : users.Or(theirs);
            }
        }
        return users ?? VoiceSet.Any;
    }

    // conditions joined by OR make a block of anyone either allows; blocks narrow one another
    private VoiceSet Conditions(IReadOnlyList<SpokenCondition> conditions, SpokenQuest quest, ModKey plugin, int depth)
    {
        VoiceSet? all = null;
        VoiceSet? block = null;
        for (var i = 0; i < conditions.Count; i++)
        {
            var one = Condition(conditions[i], quest, plugin, depth);
            if (!one.IsAny)
            {
                block = block is null ? one : block.Or(one);
            }
            if ((!conditions[i].Or || i == conditions.Count - 1) && block is not null)
            {
                all = all is null ? block : all.And(block);
                block = null;
            }
        }
        return all ?? VoiceSet.Any;
    }

    private VoiceSet Condition(SpokenCondition condition, SpokenQuest quest, ModKey plugin, int depth)
    {
        var set = condition.Test switch
        {
            SpokenTest.Other => VoiceSet.Any,
            SpokenTest.Id => _universe.Speakers([condition.Target]),
            SpokenTest.VoiceType => _universe.Voice(condition.Target) is { } voice ? _universe.Whole([voice])
                : _universe.Whole((_speech.List(condition.Target) ?? []).Select(_universe.Voice).OfType<int>()),
            SpokenTest.Alias => Alias(quest, condition.Index, plugin, depth + 1),
            SpokenTest.List => _universe.Speakers(_speech.List(condition.Target) ?? []),
            _ => _universe.Speakers(_speech.Groups.GetValueOrDefault((condition.Test, condition.Target, condition.Index)) ?? []),
        };
        return set.IsAny || condition.Holds ? set
            // who an alias leaves out is not worked out
            : condition.Test == SpokenTest.Alias ? VoiceSet.Any
            : (condition.Test == SpokenTest.VoiceType ? Defaults(plugin).Known : _known).Without(set);
    }

    private VoiceSet Alias(SpokenQuest quest, int id, ModKey plugin, int depth)
    {
        if (depth > Deepest || quest.Aliases.FirstOrDefault(a => a.Id == id) is not { } alias)
        {
            return VoiceSet.Any;
        }
        if (alias.External is { } external && Quest(external.Quest) is { } other)
        {
            return Alias(other, external.Alias, plugin, depth + 1);
        }
        if (alias.Voice is { } only && _universe.Voice(only) is { } forcing)
        {
            return _universe.Whole([forcing]);
        }
        var also = alias.Voices is not { } more ? null
            : _universe.Voice(more) is { } voice ? _universe.Whole([voice])
            : _speech.List(more) is { } items ? _universe.Whole(items.Select(_universe.Voice).OfType<int>()).Or(_universe.Speakers(items))
            : _universe.IsSpeaker(more) ? _universe.Speakers([more])
            : _speech.Groups.TryGetValue((SpokenTest.Faction, more, 0), out var members) ? _universe.Speakers(members)
            : null;
        VoiceSet With(VoiceSet set) => also is null ? set : set.Or(also);
        return alias.Forced is { } forced && _placed(forced) is { } placed ? With(_universe.Speakers([placed]))
            : alias.Created is { } created ? With(_universe.Speakers([created]))
            : alias.Conditions.Count > 0 ? With(Conditions(alias.Conditions, quest, plugin, depth + 1))
            : also is not null ? also
            : alias.Located is { } located && _placed(located) is { } there ? _universe.Speakers([there])
            : alias.Unique is { } unique ? _universe.Speakers([unique])
            : alias.Matched ? VoiceSet.Any
            : _universe.None;
    }

    // the voice types a plugin or one of its masters lets speak by default
    private (IReadOnlyList<string> Names, VoiceSet Known) Defaults(ModKey plugin)
    {
        if (!_defaults.TryGetValue(plugin, out var defaults))
        {
            HashSet<ModKey> from = [plugin, .. _masters.GetValueOrDefault(plugin) ?? []];
            var voices = Enumerable.Range(0, _speech.Voices.Count).Where(v => _speech.Voices[v].DefaultIn.Any(from.Contains)).ToHashSet();
            _defaults[plugin] = defaults = ([.. voices.Order().Select(v => _speech.Voices[v].EditorId).Distinct(StringComparer.OrdinalIgnoreCase)], _universe.Known(voices));
        }
        return defaults;
    }
}
