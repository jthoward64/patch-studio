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

    public SkyrimSpeakers(ILinkCache<ISkyrimMod, ISkyrimModGetter> links, IEnumerable<FormKey> voices)
    {
        _links = links;
        HashSet<FormKey> known = [.. voices];
        var children = links.PriorityOrder.WinningOverrides<IRaceGetter>().Where(r => (r.Flags & Race.Flag.Child) != 0).Select(r => r.FormKey).ToHashSet();
        var (factions, classes) = (new Dictionary<FormKey, IReadOnlyList<FormKey>>(), new Dictionary<FormKey, IReadOnlyList<FormKey>>());
        var voice = Reading(n => known.Contains(n.Voice.FormKey) ? [n.Voice.FormKey] : (n.Configuration.TemplateFlags & NpcConfiguration.TemplateFlag.Traits) != 0 ? null : []);
        var faction = Reading(n => (n.Configuration.TemplateFlags & NpcConfiguration.TemplateFlag.Factions) == 0
            ? [.. n.Factions.Where(f => !f.Faction.IsNull).Select(f => f.Faction.FormKey)] : null);
        var @class = Reading(n => (n.Configuration.TemplateFlags & NpcConfiguration.TemplateFlag.Stats) == 0 && !n.Class.IsNull ? [n.Class.FormKey] : null);
        foreach (var list in links.PriorityOrder.WinningOverrides<ILeveledNpcGetter>())
        {
            _ = Book.Voices(list.FormKey, voice);
        }
        foreach (var npc in links.PriorityOrder.WinningOverrides<INpcGetter>())
        {
            _ = Book.Voices(npc.FormKey, voice);
            foreach (var of in Book.Follow(npc.FormKey, faction, factions))
            {
                Book.Add(SpokenTest.Faction, of, 0, npc.FormKey);
            }
            foreach (var of in Book.Follow(npc.FormKey, @class, classes))
            {
                Book.Add(SpokenTest.Class, of, 0, npc.FormKey);
            }
            if ((npc.Configuration.TemplateFlags & NpcConfiguration.TemplateFlag.Traits) != 0)
            {
                continue;
            }
            Book.Add(SpokenTest.Sex, FormKey.Null, (npc.Configuration.Flags & NpcConfiguration.Flag.Female) != 0 ? 1 : 0, npc.FormKey);
            if (!npc.Race.IsNull)
            {
                Book.Add(SpokenTest.Race, npc.Race.FormKey, 0, npc.FormKey);
                if (children.Contains(npc.Race.FormKey))
                {
                    Book.Add(SpokenTest.Child, FormKey.Null, 0, npc.FormKey);
                }
            }
        }
        foreach (var activator in links.PriorityOrder.WinningOverrides<ITalkingActivatorGetter>())
        {
            Book.Voiced(activator.FormKey, known.Contains(activator.Voice.FormKey) ? [activator.Voice.FormKey] : []);
        }
        // a quest can put the unique actor of an alias into factions
        foreach (var alias in links.PriorityOrder.WinningOverrides<IQuestGetter>().SelectMany(q => q.Aliases).Where(a => !a.UniqueActor.IsNull))
        {
            foreach (var of in alias.Factions.Where(f => !f.IsNull))
            {
                Book.Add(SpokenTest.Faction, of.FormKey, 0, alias.UniqueActor.FormKey);
            }
        }
    }

    public SpeakerBook Book { get; } = new();

    // an actor's own, or its template's when own gives none; a leveled list's entries
    private SpawnRead Reading(Func<INpcGetter, IReadOnlyList<FormKey>?> own) => key =>
        _links.TryResolve<INpcGetter>(key, out var npc) ? (own(npc), [npc.Template.FormKey])
        : _links.TryResolve<ILeveledNpcGetter>(key, out var list) ? (null, [.. (list.Entries ?? []).Select(e => e.Data?.Reference.FormKey ?? FormKey.Null)])
        : null;
}
