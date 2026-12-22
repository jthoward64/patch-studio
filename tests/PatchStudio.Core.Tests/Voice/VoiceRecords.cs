// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Tests.Voice;

/// <summary>Skyrim records for tests of who speaks a line.</summary>
internal static class VoiceRecords
{
    public static VoiceType NewVoice(SkyrimMod mod, string editorId, bool byDefault)
    {
        var voice = mod.VoiceTypes.AddNew(editorId);
        voice.Flags = byDefault ? VoiceType.Flag.AllowDefaultDialog : 0;
        return voice;
    }

    public static Npc Actor(SkyrimMod mod, string editorId, VoiceType voice, bool female = false)
    {
        var npc = mod.Npcs.AddNew(editorId);
        npc.Voice.SetTo(voice);
        npc.Configuration.Flags = female ? NpcConfiguration.Flag.Female : 0;
        return npc;
    }

    public static Npc Templated(SkyrimMod mod, string editorId, INpcSpawnGetter template, NpcConfiguration.TemplateFlag flags = NpcConfiguration.TemplateFlag.Traits)
    {
        var npc = mod.Npcs.AddNew(editorId);
        npc.Template.SetTo(template);
        npc.Configuration.TemplateFlags = flags;
        return npc;
    }

    public static LeveledNpcEntry Entry(INpcSpawnGetter of) =>
        new() { Data = new LeveledNpcEntryData { Reference = of.ToLink(), Level = 1, Count = 1 } };

    /// <summary>A dialog responses record of the ID with a line for each text, added to the topic.</summary>
    public static DialogResponses Said(SkyrimMod mod, DialogTopic topic, uint id, params string[] lines)
    {
        var responses = new DialogResponses(new FormKey(mod.ModKey, id), SkyrimRelease.SkyrimSE);
        responses.Responses.AddRange(lines.Select((text, i) => new DialogResponse { ResponseNumber = (byte)(i + 1), Text = text }));
        topic.Responses.Add(responses);
        return responses;
    }

    /// <summary>A condition on whoever speaks, asking for the test to be true or, with holds false, not to be.</summary>
    public static ConditionFloat If(ConditionData data, bool holds = true, bool or = false) =>
        new() { CompareOperator = CompareOperator.EqualTo, ComparisonValue = holds ? 1 : 0, Data = data, Flags = or ? Condition.Flag.OR : 0 };

    public static GetIsIDConditionData Is(INpcGetter npc)
    {
        var data = new GetIsIDConditionData();
        data.Object.Link.SetTo(npc);
        return data;
    }

    public static GetIsVoiceTypeConditionData Sounds(ISkyrimMajorRecordGetter voiceOrList)
    {
        var data = new GetIsVoiceTypeConditionData();
        data.VoiceTypeOrList.Link.SetTo(voiceOrList.FormKey);
        return data;
    }

    public static GetInFactionConditionData In(IFactionGetter faction)
    {
        var data = new GetInFactionConditionData();
        data.Faction.Link.SetTo(faction);
        return data;
    }

    public static GetIsAliasRefConditionData Fills(int alias) => new() { ReferenceAliasIndex = alias };

    public static GetIsSexConditionData Female { get; } = new() { MaleFemaleGender = MaleFemaleGender.Female };
}
