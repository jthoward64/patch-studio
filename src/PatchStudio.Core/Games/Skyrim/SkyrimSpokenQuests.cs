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

/// <summary>Skyrim's quests, aliases and conditions as far as they tell who speaks.</summary>
internal sealed class SkyrimSpokenQuests(ILinkCache<ISkyrimMod, ISkyrimModGetter> links)
{
    private const double Tolerance = 0.001;

    public SpokenQuest? Quest(FormKey key) => !links.TryResolve<IQuestGetter>(key, out var quest) ? null : new(
        (quest.Flags & Mutagen.Bethesda.Skyrim.Quest.Flag.ExcludeFromDialogExport) == 0,
        [.. quest.DialogConditions.Select(Condition)],
        [.. quest.Aliases.Select(a => Alias(quest, a))]);

    public SpokenCondition Condition(IConditionGetter condition)
    {
        var data = condition.Data;
        var (test, target, index) = data.RunOnType != Mutagen.Bethesda.Skyrim.Condition.RunOnType.Subject ? (SpokenTest.Other, FormKey.Null, 0) : data switch
        {
            IGetIsIDConditionDataGetter id => (SpokenTest.Id, Link(id.Object), 0),
            IGetIsVoiceTypeConditionDataGetter voice => (SpokenTest.VoiceType, Link(voice.VoiceTypeOrList), 0),
            IGetIsAliasRefConditionDataGetter alias => (SpokenTest.Alias, FormKey.Null, alias.ReferenceAliasIndex),
            IGetInFactionConditionDataGetter faction => (SpokenTest.Faction, Link(faction.Faction), 0),
            // an actor of the faction can come to any rank
            IGetFactionRankConditionDataGetter rank => (SpokenTest.Faction, Link(rank.Faction), 0),
            IGetIsClassConditionDataGetter @class => (SpokenTest.Class, Link(@class.Class), 0),
            IGetIsRaceConditionDataGetter race => (SpokenTest.Race, Link(race.Race), 0),
            IGetIsSexConditionDataGetter sex => (SpokenTest.Sex, FormKey.Null, sex.MaleFemaleGender == MaleFemaleGender.Female ? 1 : 0),
            IIsInListConditionDataGetter list => (SpokenTest.List, Link(list.FormList), 0),
            IIsChildConditionDataGetter => (SpokenTest.Child, FormKey.Null, 0),
            _ => (SpokenTest.Other, FormKey.Null, 0),
        };
        return new(test, target, index, (condition.Flags & Mutagen.Bethesda.Skyrim.Condition.Flag.OR) != 0, Holds(condition));
    }

    private SpokenAlias Alias(IQuestGetter quest, IQuestAliasGetter alias) => new(
        (int)alias.ID,
        alias.External is { AliasID: { } external } other && !other.Quest.IsNull ? (other.Quest.FormKey, external) : null,
        Key(alias.VoiceTypes.FormKey), Key(alias.ForcedReference.FormKey), Key(alias.CreateReferenceToObject?.Object.FormKey ?? FormKey.Null),
        [.. alias.Conditions.Select(Condition)],
        Located(quest, alias), Key(alias.UniqueActor.FormKey),
        alias.FindMatchingRefFromEvent is not null || alias.FindMatchingRefNearAlias is not null);

    // a reference of the alias's reference type in the location its location alias names
    private FormKey? Located(IQuestGetter quest, IQuestAliasGetter alias) =>
        alias.Location is { AliasID: { } at } place && quest.Aliases.FirstOrDefault(a => a.ID == at) is { } from
            && from.SpecificLocation.TryResolve(links, out var location)
        ? Key(location.LocationRefTypesReferences().FirstOrDefault(r => r.LocationRefType.FormKey == place.RefType.FormKey)?.Ref.FormKey ?? FormKey.Null)
        : null;

    private static FormKey? Key(FormKey key) => key.IsNull ? null : key;

    private static FormKey Link<T>(IFormLinkOrIndexGetter<T> link)
        where T : class, IMajorRecordGetter =>
        link.UsesLink() ? link.Link.FormKey : FormKey.Null;

    // whether the comparison asks for the test to be true: equal to 1, or not equal to 0
    private bool Holds(IConditionGetter condition)
    {
        var wanted = condition.CompareOperator switch
        {
            CompareOperator.EqualTo => 1,
            CompareOperator.NotEqualTo => 0,
            _ => (int?)null,
        };
        return wanted is { } value && condition switch
        {
            IConditionFloatGetter number => Math.Abs(number.ComparisonValue - value) < Tolerance,
            IConditionGlobalGetter global => global.ComparisonValue.TryResolve(links, out var record) && record switch
            {
                IGlobalFloatGetter { Data: { } data } => Math.Abs(data - value) < Tolerance,
                IGlobalIntGetter { Data: { } data } => data == value,
                IGlobalShortGetter { Data: { } data } => data == value,
                _ => false,
            },
            _ => false,
        };
    }
}
