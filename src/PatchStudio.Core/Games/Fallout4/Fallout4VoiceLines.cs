// SPDX-FileCopyrightText: 2022-2023 nickp
// SPDX-FileCopyrightText: 2022-2025 Justin Swanson
// SPDX-FileCopyrightText: 2025-2026 Elscrux
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only
// Ported from https://github.com/Mutagen-Modding/Mutagen 0188012c607ce8bb283d2704400d37737f089134: Mutagen.Bethesda.Skyrim/Records/Assets/VoiceType/VoiceTypeAssetLookup.cs

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Voice;

namespace PatchStudio.Core.Games.Fallout4;

internal sealed class Fallout4VoiceLines : IVoiceLines
{
    public bool HasLipFormat => true;

    public Speech Read(IReadOnlyList<IModGetter> loadOrder)
    {
        List<IFallout4ModGetter> mods = [.. loadOrder.Cast<IFallout4ModGetter>()];
        var links = mods.ToImmutableLinkCache<IFallout4Mod, IFallout4ModGetter>();
        var defaults = mods.SelectMany(m => m.VoiceTypes.Where(v => (v.Flags & VoiceType.Flag.AllowDefaultDialog) != 0).Select(v => (v.FormKey, m.ModKey)))
            .ToLookup(v => v.FormKey, v => v.ModKey);
        List<SpokenVoice> voices =
        [
            .. links.PriorityOrder.WinningOverrides<IVoiceTypeGetter>().Where(v => v.EditorID is not null)
                .Select(v => new SpokenVoice(v.FormKey, v.EditorID!, [.. defaults[v.FormKey]], (v.Flags & VoiceType.Flag.Female) != 0)),
        ];
        var speakers = new Fallout4Speakers(links, voices.Select(v => v.Key));
        var quests = new Fallout4SpokenQuests(links);
        var scenes = new Dictionary<FormKey, int>();
        foreach (var action in links.PriorityOrder.WinningOverrides<ISceneGetter>().SelectMany(s => s.Actions))
        {
            void Says(int? alias, params IFormLinkNullableGetter<IDialogTopicGetter>[] topics)
            {
                foreach (var topic in topics.Where(t => alias is not null && !t.IsNull))
                {
                    _ = scenes.TryAdd(topic.FormKey, alias!.Value);
                }
            }
            Says(action.AliasID, action.Topic, action.NpcPositiveResponse, action.NpcNegativeResponse, action.NpcNeutralResponse, action.NpcQuestionResponse);
            // with nobody to talk to, the action's own actor says the player's side
            Says(
                action.DialogueTargetActorId is null ? action.AliasID : Fallout4SpokenQuests.PlayerAlias,
                action.PlayerPositiveResponse, action.PlayerNegativeResponse, action.PlayerNeutralResponse, action.PlayerQuestionResponse);
        }
        var users = links.PriorityOrder.WinningOverrides<IDialogResponsesGetter>().Where(r => !r.SharedDialog.IsNull)
            .GroupBy(r => r.SharedDialog.FormKey, r => r.FormKey).ToDictionary(g => g.Key, g => (IReadOnlyList<FormKey>)[.. g]);
        SpokenResponses? Spoken(IModContext<IDialogResponsesGetter> context)
        {
            if (!context.TryGetParentSimpleContext<IDialogTopicGetter>(out var parent))
            {
                return null;
            }
            var record = context.Record;
            var topic = links.ResolveAll<IDialogTopicGetter>(parent.Record.FormKey).FirstOrDefault(t => !t.Quest.IsNull) ?? parent.Record;
            if (topic.Quest.IsNull)
            {
                return null;
            }
            var scene = record.Speaker.FormKey == Fallout4Speakers.Player ? Fallout4SpokenQuests.PlayerAlias : scenes.TryGetValue(topic.FormKey, out var alias) ? alias : (int?)null;
            var speaker = record.Speaker.IsNull || record.Speaker.FormKey == Fallout4Speakers.Player ? (FormKey?)null : record.Speaker.FormKey;
            var name = string.IsNullOrEmpty(record.OverrideFileName) ? $"{record.FormKey.ID:X8}" : record.OverrideFileName;
            return new(
                record.FormKey, topic.FormKey, topic.Quest.FormKey,
                scene,
                // its files are there even when no record uses it
                topic.Subtype == DialogTopic.SubtypeEnum.SharedInfo && users.ContainsKey(record.FormKey), !record.SharedDialog.IsNull,
                speaker,
                quests.Conditions(record, scene == Fallout4SpokenQuests.PlayerAlias),
                [
                    .. record.Responses.Where(r => r.Sound.IsNull && !string.IsNullOrWhiteSpace(r.Text.String))
                        .Select(r => new SpokenLine(r.ResponseNumber, $"{name}_{r.ResponseNumber}", r.Text.String!)),
                ]);
        }
        return new Speech(links)
        {
            Voices = voices,
            Speakers = speakers.Book.Speakers,
            Players = speakers.Players,
            Groups = speakers.Book.Groups,
            Looping = speakers.Book.Looping,
            List = key => key == Fallout4Speakers.Player ? speakers.Players : links.TryResolve<IFormListGetter>(key, out var list) ? [.. list.Items.Select(i => i.FormKey)] : null,
            Quest = quests.Quest,
            SharedUsers = users,
            Find = key => links.TryResolveSimpleContext<IDialogResponsesGetter>(key, out var found) ? Spoken(found) : null,
            Responses = mods.AsEnumerable().Reverse().WinningContextOverrides<IFallout4Mod, IFallout4ModGetter, IDialogResponses, IDialogResponsesGetter>(links)
                .Select(Spoken).OfType<SpokenResponses>(),
        };
    }
}
