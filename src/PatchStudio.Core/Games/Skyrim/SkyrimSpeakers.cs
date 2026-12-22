// SPDX-FileCopyrightText: 2022-2023 nickp
// SPDX-FileCopyrightText: 2022-2025 Justin Swanson
// SPDX-FileCopyrightText: 2025-2026 Elscrux
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only
// Ported from https://github.com/Mutagen-Modding/Mutagen 0188012c607ce8bb283d2704400d37737f089134: Mutagen.Bethesda.Skyrim/Records/Assets/VoiceType/VoiceTypeAssetLookup.cs

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Voice;

namespace PatchStudio.Core.Games.Skyrim;

/// <summary>Skyrim's actors, leveled lists and talking activators with the voice types each can have, and who is of each faction, class, race and sex.</summary>
internal sealed class SkyrimSpeakers
{
    private readonly ILinkCache<ISkyrimMod, ISkyrimModGetter> _links;
    private readonly HashSet<FormKey> _voices;
    private readonly Dictionary<FormKey, IReadOnlyList<FormKey>> _speakers = [];
    private readonly Dictionary<(SpokenTest Test, FormKey Target, int Index), List<FormKey>> _groups = [];
    private readonly HashSet<FormKey> _looping = [];

    public SkyrimSpeakers(ILinkCache<ISkyrimMod, ISkyrimModGetter> links, IEnumerable<FormKey> voices)
    {
        (_links, _voices) = (links, [.. voices]);
        var children = links.PriorityOrder.WinningOverrides<IRaceGetter>().Where(r => (r.Flags & Race.Flag.Child) != 0).Select(r => r.FormKey).ToHashSet();
        var (factions, classes) = (new Dictionary<FormKey, IReadOnlyList<FormKey>>(), new Dictionary<FormKey, IReadOnlyList<FormKey>>());
        foreach (var list in links.PriorityOrder.WinningOverrides<ILeveledNpcGetter>())
        {
            _ = Voices(list.FormKey, list.FormKey);
        }
        foreach (var npc in links.PriorityOrder.WinningOverrides<INpcGetter>())
        {
            _ = Voices(npc.FormKey, npc.FormKey);
            var flags = npc.Configuration.TemplateFlags;
            foreach (var faction in Follow(npc.FormKey, npc.FormKey, n => (n.Configuration.TemplateFlags & NpcConfiguration.TemplateFlag.Factions) == 0
                ? [.. n.Factions.Where(f => !f.Faction.IsNull).Select(f => f.Faction.FormKey)] : null, [], factions))
            {
                Add(SpokenTest.Faction, faction, 0, npc.FormKey);
            }
            foreach (var @class in Follow(npc.FormKey, npc.FormKey, n => (n.Configuration.TemplateFlags & NpcConfiguration.TemplateFlag.Stats) == 0 && !n.Class.IsNull
                ? [n.Class.FormKey] : null, [], classes))
            {
                Add(SpokenTest.Class, @class, 0, npc.FormKey);
            }
            if ((flags & NpcConfiguration.TemplateFlag.Traits) != 0)
            {
                continue;
            }
            Add(SpokenTest.Sex, FormKey.Null, (npc.Configuration.Flags & NpcConfiguration.Flag.Female) != 0 ? 1 : 0, npc.FormKey);
            if (!npc.Race.IsNull)
            {
                Add(SpokenTest.Race, npc.Race.FormKey, 0, npc.FormKey);
                if (children.Contains(npc.Race.FormKey))
                {
                    Add(SpokenTest.Child, FormKey.Null, 0, npc.FormKey);
                }
            }
        }
        foreach (var activator in links.PriorityOrder.WinningOverrides<ITalkingActivatorGetter>())
        {
            _speakers[activator.FormKey] = _voices.Contains(activator.Voice.FormKey) ? [activator.Voice.FormKey] : [];
        }
        // a quest can put the unique actor of an alias into factions
        foreach (var alias in links.PriorityOrder.WinningOverrides<IQuestGetter>().SelectMany(q => q.Aliases).Where(a => !a.UniqueActor.IsNull))
        {
            foreach (var faction in alias.Factions.Where(f => !f.IsNull))
            {
                Add(SpokenTest.Faction, faction.FormKey, 0, alias.UniqueActor.FormKey);
            }
        }
    }

    public IReadOnlyDictionary<FormKey, IReadOnlyList<FormKey>> Speakers => _speakers;

    public IReadOnlyDictionary<(SpokenTest Test, FormKey Target, int Index), IReadOnlyList<FormKey>> Groups =>
        _groups.ToDictionary(g => g.Key, g => (IReadOnlyList<FormKey>)g.Value);

    public IReadOnlyList<FormKey> Looping => [.. _looping];

    private void Add(SpokenTest test, FormKey target, int index, FormKey speaker)
    {
        if (!_groups.TryGetValue((test, target, index), out var group))
        {
            _groups[(test, target, index)] = group = [];
        }
        group.Add(speaker);
    }

    private IReadOnlyList<FormKey> Voices(FormKey spawn, FormKey from) => Follow(
        spawn, from,
        n => _voices.Contains(n.Voice.FormKey) ? [n.Voice.FormKey] : (n.Configuration.TemplateFlags & NpcConfiguration.TemplateFlag.Traits) != 0 ? null : [],
        [], _speakers);

    /// <summary>What an actor has, or its template when it takes that from one, or everything a leveled list's entries have.</summary>
    /// <param name="spawn">The actor or leveled list.</param>
    /// <param name="from">The record that led to it.</param>
    /// <param name="own">What an actor has itself; null to ask its template.</param>
    /// <param name="walked">The records on the way to it.</param>
    /// <param name="found">Where to keep and look up what each record was found to have.</param>
    private IReadOnlyList<FormKey> Follow(
        FormKey spawn, FormKey from, Func<INpcGetter, IReadOnlyList<FormKey>?> own, HashSet<FormKey> walked, Dictionary<FormKey, IReadOnlyList<FormKey>> found)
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
        var has =
            _links.TryResolve<INpcGetter>(spawn, out var npc) ? own(npc) ?? (npc.Template.IsNull ? [] : Follow(npc.Template.FormKey, spawn, own, walked, found))
            : _links.TryResolve<ILeveledNpcGetter>(spawn, out var list)
                ? [.. (list.Entries ?? []).Select(e => e.Data?.Reference.FormKey ?? FormKey.Null).Where(k => !k.IsNull).Distinct().SelectMany(k => Follow(k, spawn, own, walked, found)).Distinct()]
            : [];
        _ = walked.Remove(spawn);
        found[spawn] = has;
        return has;
    }
}
