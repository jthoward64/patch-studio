// SPDX-FileCopyrightText: 2022-2023 nickp
// SPDX-FileCopyrightText: 2022-2025 Justin Swanson
// SPDX-FileCopyrightText: 2025-2026 Elscrux
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only
// Ported from https://github.com/Mutagen-Modding/Mutagen 0188012c607ce8bb283d2704400d37737f089134: Mutagen.Bethesda.Skyrim/Records/Assets/VoiceType/VoiceTypeAssetLookup.cs

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Voice;

namespace PatchStudio.Core.Games.Skyrim;

internal sealed class SkyrimVoiceLines : IVoiceLines
{
    // a file name holds this much of the quest's and topic's editor IDs together
    private const int NameLength = 25;
    private const int QuestLength = 10;

    public bool HasLipFormat => false;

    public Speech Read(IReadOnlyList<IModGetter> loadOrder)
    {
        List<ISkyrimModGetter> mods = [.. loadOrder.Cast<ISkyrimModGetter>()];
        var links = mods.ToImmutableLinkCache<ISkyrimMod, ISkyrimModGetter>();
        var defaults = mods.SelectMany(m => m.VoiceTypes.Where(v => (v.Flags & VoiceType.Flag.AllowDefaultDialog) != 0).Select(v => (v.FormKey, m.ModKey)))
            .ToLookup(v => v.FormKey, v => v.ModKey);
        List<SpokenVoice> voices =
        [
            .. links.PriorityOrder.WinningOverrides<IVoiceTypeGetter>().Where(v => v.EditorID is not null)
                .Select(v => new SpokenVoice(v.FormKey, v.EditorID!, [.. defaults[v.FormKey]], (v.Flags & VoiceType.Flag.Female) != 0)),
        ];
        var speakers = new SkyrimSpeakers(links, voices.Select(v => v.Key));
        var quests = new SkyrimSpokenQuests(links);
        var scenes = new Dictionary<FormKey, int>();
        foreach (var action in links.PriorityOrder.WinningOverrides<ISceneGetter>().SelectMany(s => s.Actions))
        {
            if (action.Type == SceneAction.TypeEnum.Dialog && !action.Topic.IsNull && action.ActorID is { } actor)
            {
                _ = scenes.TryAdd(action.Topic.FormKey, actor);
            }
        }
        SpokenResponses? Spoken(IModContext<IDialogResponsesGetter> context)
        {
            if (!context.TryGetParentSimpleContext<IDialogTopicGetter>(out var parent))
            {
                return null;
            }
            var record = context.Record;
            var topic = links.TryResolve<IDialogTopicGetter>(parent.Record.FormKey, out var winning) ? winning : parent.Record;
            if (!links.TryResolve<IQuestGetter>(topic.Quest.FormKey, out var quest))
            {
                return null;
            }
            var name = Name(quest.EditorID ?? "", topic.EditorID ?? "");
            return new(
                record.FormKey, topic.FormKey, quest.FormKey,
                topic.Subtype == DialogTopic.SubtypeEnum.Scene && scenes.TryGetValue(topic.FormKey, out var alias) ? alias : null,
                topic.Subtype == DialogTopic.SubtypeEnum.SharedInfo, !record.ResponseData.IsNull,
                record.Speaker.IsNull ? null : record.Speaker.FormKey,
                [.. record.Conditions.Select(quests.Condition)],
                [
                    .. record.Responses.Where(r => r.Sound.IsNull && !string.IsNullOrWhiteSpace(r.Text.String))
                        .Select(r => new SpokenLine(r.ResponseNumber, $"{name}_{record.FormKey.ID:X8}_{r.ResponseNumber}", r.Text.String!)),
                ]);
        }
        return new Speech(links)
        {
            Voices = voices,
            Speakers = speakers.Book.Speakers,
            Groups = speakers.Book.Groups,
            Looping = speakers.Book.Looping,
            List = key => links.TryResolve<IFormListGetter>(key, out var list) ? [.. list.Items.Select(i => i.FormKey)] : null,
            Quest = quests.Quest,
            SharedUsers = links.PriorityOrder.WinningOverrides<IDialogResponsesGetter>().Where(r => !r.ResponseData.IsNull)
                .GroupBy(r => r.ResponseData.FormKey, r => r.FormKey).ToDictionary(g => g.Key, g => (IReadOnlyList<FormKey>)[.. g]),
            Find = key => links.TryResolveSimpleContext<IDialogResponsesGetter>(key, out var found) ? Spoken(found) : null,
            Responses = mods.AsEnumerable().Reverse().WinningContextOverrides<ISkyrimMod, ISkyrimModGetter, IDialogResponses, IDialogResponsesGetter>(links)
                .Select(Spoken).OfType<SpokenResponses>(),
        };
    }

    // <quest>_<topic>, the quest's editor ID cut first when together they are too long
    private static string Name(string quest, string topic)
    {
        var (questLength, topicLength) = (quest.Length, topic.Length);
        if (questLength + topicLength > NameLength)
        {
            (questLength, topicLength) = questLength > QuestLength ? (QuestLength, NameLength - QuestLength) : (questLength, NameLength - questLength);
        }
        return $"{quest[..questLength]}_{(topic.Length > topicLength ? topic[..topicLength] : topic)}";
    }
}
