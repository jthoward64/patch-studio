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
using PatchStudio.Core.Voice;
using Flag = Mutagen.Bethesda.Fallout4.Condition.Flag;
using Function = Mutagen.Bethesda.Fallout4.Condition.Function;
using QuestFlag = Mutagen.Bethesda.Fallout4.Quest.Flag;
using RunOn = Mutagen.Bethesda.Fallout4.Condition.RunOnType;

namespace PatchStudio.Core.Games.Fallout4;

/// <summary>Fallout 4's quests, aliases and conditions as far as they tell who speaks.</summary>
internal sealed class Fallout4SpokenQuests(ILinkCache<IFallout4Mod, IFallout4ModGetter> links)
{
    /// <summary>The alias that is the player in every quest.</summary>
    public const int PlayerAlias = -2;

    private static readonly SpokenAlias Player = new(PlayerAlias, null, Fallout4Speakers.Player, null, null, [], null, null, false, null);

    /// <summary>The last version of a quest that has its data; a plugin adding topics to a quest can hold it with nothing else.</summary>
    public static IQuestGetter? Whole(ILinkCache links, FormKey key) => links.ResolveAll<IQuestGetter>(key).FirstOrDefault(q => q.Data is not null);

    public SpokenQuest? Quest(FormKey key) => Whole(links, key) is not { } quest ? null : new(
        (quest.Data?.Flags & QuestFlag.ExcludeFromDialogExport) is null or 0,
        [.. quest.DialogConditions.Select(Condition)], InScenes: false,
        [.. (quest.Aliases ?? []).OfType<IQuestReferenceAliasGetter>().Select(Alias), Player]);

    /// <summary>The conditions of a dialog responses record with those of the group it is in.</summary>
    /// <param name="record">The record.</param>
    /// <param name="player">Whether the player says it.</param>
    public IReadOnlyList<SpokenCondition> Conditions(IDialogResponsesGetter record, bool player)
    {
        SpokenCondition Read(IConditionGetter condition) => Condition(condition, player);
        List<SpokenCondition> group = links.TryResolve<IDialogResponsesGetter>(record.DialogGroup.FormKey, out var of) ? [.. of.Conditions.Select(Read)] : [];
        if (group.Count > 0)
        {
            group[^1] = group[^1] with { Or = false };
        }
        return [.. group, .. record.Conditions.Select(Read)];
    }

    private SpokenCondition Condition(IConditionGetter condition) => Condition(condition, player: false);

    private SpokenCondition Condition(IConditionGetter condition, bool player)
    {
        var record = (condition.Flags & Flag.ParametersUseAliases) == 0;
        var (test, target, index) =
            (condition.Flags & Flag.SwapSubjectAndTarget) != 0
            || condition.Data is not IFunctionConditionDataGetter data
            || !(data.RunOnType == RunOn.Subject || (player && data.RunOnType == RunOn.Reference && data.Reference.FormKey == Fallout4Speakers.PlayerReference))
                ? (SpokenTest.Other, FormKey.Null, 0)
                : data.Function switch
                {
                    Function.GetIsAliasRef => (SpokenTest.Alias, FormKey.Null, data.ParameterOneNumber),
                    Function.GetIsSex => (SpokenTest.Sex, FormKey.Null, data.ParameterOneNumber == 1 ? 1 : 0),
                    Function.IsChild => (SpokenTest.Child, FormKey.Null, 0),
                    Function.GetIsID when record && data.ParameterOneRecord.FormKey == Fallout4Speakers.Player => (SpokenTest.List, Fallout4Speakers.Player, 0),
                    Function.GetIsID when record => (SpokenTest.Id, data.ParameterOneRecord.FormKey, 0),
                    Function.GetIsVoiceType when record => (SpokenTest.VoiceType, data.ParameterOneRecord.FormKey, 0),
                    // an actor of the faction can come to any rank
                    Function.GetInFaction or Function.GetFactionRank when record =>
                        (SpokenTest.Faction, data.ParameterOneRecord.FormKey, 0),
                    Function.GetIsClass when record => (SpokenTest.Class, data.ParameterOneRecord.FormKey, 0),
                    Function.GetIsRace when record => (SpokenTest.Race, data.ParameterOneRecord.FormKey, 0),
                    Function.IsInList when record => (SpokenTest.List, data.ParameterOneRecord.FormKey, 0),
                    _ => (SpokenTest.Other, FormKey.Null, 0),
                };
        return new(test, target, index, (condition.Flags & Flag.OR) != 0, Holds(condition));
    }

    private SpokenAlias Alias(IQuestReferenceAliasGetter alias)
    {
        var voices = alias.ForcedReference.FormKey == Fallout4Speakers.PlayerReference || alias.UniqueActor.FormKey == Fallout4Speakers.Player
            ? Fallout4Speakers.Player : Key(alias.VoiceTypes.FormKey);
        // either tells who it is whatever else the alias asks
        var told = voices is not null || !alias.UniqueActor.IsNull;
        return new(
            (int)alias.ID,
            alias.External is { AliasID: { } external } other && !other.Quest.IsNull ? (other.Quest.FormKey, external) : null,
            voices, told ? null : Key(alias.ForcedReference.FormKey), told ? null : Key(alias.CreateReferenceToObject?.Object.FormKey ?? FormKey.Null),
            told ? [] : [.. alias.Conditions.Select(Condition)],
            null, Key(alias.UniqueActor.FormKey),
            alias.FindMatchingRefFromEvent is not null || alias.FindMatchingRefNearAlias is not null || alias.Location is not null,
            Key(alias.ForcedVoice.FormKey));
    }

    private static FormKey? Key(FormKey key) => key.IsNull ? null : key;

    private bool Holds(IConditionGetter condition) => Asked.True(
        condition.CompareOperator switch
        {
            CompareOperator.EqualTo => true,
            CompareOperator.NotEqualTo => false,
            _ => null,
        },
        condition switch
        {
            IConditionFloatGetter number => number.ComparisonValue,
            IConditionGlobalGetter global when global.ComparisonValue.TryResolve(links, out var value) => value switch
            {
                IGlobalFloatGetter { Data: { } data } => data,
                IGlobalIntGetter { Data: { } data } => data,
                IGlobalShortGetter { Data: { } data } => data,
                IGlobalBoolGetter { Data: { } data } => data ? 1 : 0,
                _ => null,
            },
            _ => null,
        });
}
