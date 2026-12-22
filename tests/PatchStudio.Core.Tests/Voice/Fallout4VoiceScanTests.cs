// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Voice;

/// <summary>Who speaks a line and the file looked for, on a Fallout 4 modlist on disk whose lines have no files unless a test gives them.</summary>
public sealed class Fallout4VoiceScanTests : IDisposable
{
    private const int Nick = 0;
    private const int Anyone = 1;

    private static readonly ModKey Game = ModKey.FromFileName("Fallout4.esm");
    private static readonly ModKey Dlc = ModKey.FromFileName("DLCCoast.esm");

    private readonly TempTree _tree = new();
    private readonly Fallout4Mod _game = new(Game, Fallout4Release.Fallout4);
    private readonly Fallout4Mod _dlc = new(Dlc, Fallout4Release.Fallout4);
    private readonly VoiceType _gangFemale;
    private readonly VoiceType _gangMale;
    private readonly Npc _nick;
    private readonly Quest _quest;

    public Fallout4VoiceScanTests()
    {
        _ = Voice("MaleBoston", byDefault: true);
        _gangFemale = Voice("GangFemale");
        _gangMale = Voice("GangMale");
        var player = new Npc(FormKey.Factory("000007:Fallout4.esm"), Fallout4Release.Fallout4) { EditorID = "Player" };
        player.Voice.SetTo(Voice("PlayerVoiceMale01"));
        _game.Npcs.Add(player);
        var wife = Actor("SpouseFemale", Voice("PlayerVoiceFemale01"));
        wife.Flags = Npc.Flag.Female;
        _game.DefaultObjects.AddNew("PlayerSpouseFemale_DO").Object.SetTo(wife);
        _nick = Actor("Nick", Voice("NickVoice"));
        _quest = _game.Quests.AddNew("TalkQuest");
        _quest.Data = new QuestData();
        var nick = new QuestReferenceAlias { ID = Nick, Name = "Nick" };
        nick.UniqueActor.SetTo(_nick);
        _quest.Aliases = [nick, new QuestReferenceAlias { ID = Anyone, Name = "Anyone" }];
    }

    [Fact]
    public void ALineIsLookedForByItsRecordAndNumberAloneUnderThePluginDefiningItOrByTheNameTheRecordGives()
    {
        var topic = Topic(_quest);
        var hello = Said(topic, 0x900, "Hello", "Bye", "");
        hello.Speaker.SetTo(_nick);
        var named = Said(topic, 0x901, "Named");
        named.Speaker.SetTo(_nick);
        named.OverrideFileName = "Greeting";
        _tree.File("game/Data/Sound/Voice/Fallout4.esm/NickVoice/00000900_1.fuz");

        Read().ShouldBe(["900 2 Fallout4.esm 00000900_2 [NickVoice]", "901 1 Fallout4.esm Greeting_1 [NickVoice]"]);
    }

    [Fact]
    public void AFileCountsAsUnderAnotherNameOnlyWhenItIsNamedForTheLinesOwnRecord()
    {
        var topic = Topic(_quest);
        var (own, others) = (Said(topic, 0x900, "Own"), Said(topic, 0x901, "Another's"));
        foreach (var (responses, name) in new[] { (own, "0000BEEF_1"), (others, "0000CAFE_1") })
        {
            responses.Speaker.SetTo(_nick);
            responses.OverrideFileName = name;
        }
        _tree.File("game/Data/Sound/Voice/Fallout4.esm/NickVoice/0000F00D_1_1.xwm");
        _tree.File("game/Data/Sound/Voice/Fallout4.esm/NickVoice/00000900_1.xwm");

        Read().ShouldBe(
        [
            "900 1 Fallout4.esm 0000BEEF_1_1 [NickVoice] Sound/Voice/Fallout4.esm/NickVoice/00000900_1.xwm",
            "901 1 Fallout4.esm 0000CAFE_1_1 [NickVoice]",
        ]);
    }

    [Fact]
    public void InASceneAnActionsAliasSpeaksAndThePlayersResponsesAreThePlayersOnlyWhenTheActionHasSomeoneToTalkTo()
    {
        var (says, answer, own) = (Topic(_quest), Topic(_quest), Topic(_quest));
        _ = Said(says, 0x900, "Nick asks");
        _ = Said(answer, 0x901, "The player answers");
        _ = Said(own, 0x902, "Nick goes on");
        var scene = new Scene(_game) { EditorID = "TalkScene" };
        var talk = new SceneAction { Type = new SceneActionTypicalType { Type = SceneAction.TypeEnum.PlayerDialogue }, AliasID = Nick, DialogueTargetActorId = Anyone };
        talk.Topic.SetTo(says);
        talk.PlayerPositiveResponse.SetTo(answer);
        var alone = new SceneAction { Type = new SceneActionTypicalType { Type = SceneAction.TypeEnum.PlayerDialogue }, AliasID = Nick };
        alone.PlayerPositiveResponse.SetTo(own);
        scene.Actions.AddRange([talk, alone]);
        _quest.Scenes.Add(scene);

        Read().ShouldBe(
        [
            "900 1 Fallout4.esm 00000900_1 [NickVoice]",
            "901 1 Fallout4.esm 00000901_1 [PlayerVoiceFemale01 PlayerVoiceMale01]",
            "902 1 Fallout4.esm 00000902_1 [NickVoice]",
        ]);
    }

    [Fact]
    public void ThePlayersSexPicksThePlayersVoiceWhetherAskedOfTheSpeakerOrThePlayersReference()
    {
        var topic = Topic(_quest);
        var hers = Said(topic, 0x900, "Hers");
        hers.Speaker.SetTo(Player);
        hers.Conditions.Add(If(Condition.Function.GetIsSex, number: 1));
        var his = Said(topic, 0x901, "His");
        his.Speaker.SetTo(Player);
        var asked = If(Condition.Function.GetIsSex, number: 0);
        ((FunctionConditionData)asked.Data).RunOnType = Condition.RunOnType.Reference;
        ((FunctionConditionData)asked.Data).Reference.SetTo(FormKey.Factory("000014:Fallout4.esm"));
        his.Conditions.Add(asked);

        Read().ShouldBe(["900 1 Fallout4.esm 00000900_1 [PlayerVoiceFemale01]", "901 1 Fallout4.esm 00000901_1 [PlayerVoiceMale01]"]);
    }

    [Fact]
    public void ARecordIsAlsoHeldToTheConditionsOfItsGroup()
    {
        var topic = Topic(_quest);
        var group = Said(topic, 0x900);
        group.Conditions.Add(If(Condition.Function.GetIsID, _nick));
        var member = Said(topic, 0x901, "In the group");
        member.DialogGroup.SetTo(group);
        _ = Said(topic, 0x902, "Anyone's");

        Read().ShouldBe(["901 1 Fallout4.esm 00000901_1 [NickVoice]", "902 1 Fallout4.esm 00000902_1 [MaleBoston]"]);
    }

    [Fact]
    public void AnActorWithTraitsFromATemplateHasTheTemplatesVoicesAndNotItsOwn()
    {
        var gang = _game.LeveledNpcs.AddNew("Gang");
        gang.Entries =
        [
            .. new[] { Actor("Her", _gangFemale), Actor("Him", _gangMale) }
                .Select(n => new LeveledNpcEntry { Data = new LeveledNpcEntryData { Reference = n.ToLink<INpcSpawnGetter>(), Level = 1, Count = 1 } }),
        ];
        var member = Actor("Member", _gangMale);
        member.UseTemplateActors = Npc.TemplateActorType.Traits;
        member.DefaultTemplate.SetTo(gang);
        var line = Said(Topic(_quest), 0x900, "Ours");
        line.Speaker.SetTo(member);

        Read().ShouldBe(["900 1 Fallout4.esm 00000900_1 [GangFemale GangMale]"]);
    }

    [Fact]
    public void APluginHoldingAQuestWithoutItsDataToAddATopicLeavesTheQuestsAliasesAsTheyWere()
    {
        var holder = new Quest(_quest.FormKey, Fallout4Release.Fallout4);
        _dlc.Quests.Add(holder);
        var topic = new DialogTopic(_dlc);
        topic.Quest.SetTo(_quest);
        holder.DialogTopics.Add(topic);
        var added = new DialogResponses(new FormKey(Dlc, 0xA00), Fallout4Release.Fallout4);
        added.Responses.Add(new DialogResponse { ResponseNumber = 1, Text = "Added" });
        added.Conditions.Add(If(Condition.Function.GetIsAliasRef, number: Nick));
        topic.Responses.Add(added);

        Read().ShouldBe(["A00 1 DLCCoast.esm 00000A00_1 [NickVoice]"]);
    }

    public void Dispose() => _tree.Dispose();

    private static IFormLinkGetter<INpcGetter> Player { get; } = FormKey.Factory("000007:Fallout4.esm").ToLink<INpcGetter>();

    private static ConditionFloat If(Condition.Function function, Npc? record = null, int number = 0)
    {
        var data = new FunctionConditionData { Function = function, ParameterOneNumber = number };
        if (record is not null)
        {
            data.ParameterOneRecord.SetTo(record.FormKey);
        }
        return new() { CompareOperator = CompareOperator.EqualTo, ComparisonValue = 1, Data = data };
    }

    private static DialogResponses Said(DialogTopic topic, uint id, params string[] lines)
    {
        var responses = new DialogResponses(new FormKey(Game, id), Fallout4Release.Fallout4);
        responses.Responses.AddRange(lines.Select((text, i) => new DialogResponse { ResponseNumber = (byte)(i + 1), Text = text }));
        topic.Responses.Add(responses);
        return responses;
    }

    private VoiceType Voice(string editorId, bool byDefault = false)
    {
        var voice = _game.VoiceTypes.AddNew(editorId);
        voice.Flags = byDefault ? VoiceType.Flag.AllowDefaultDialog : 0;
        return voice;
    }

    private Npc Actor(string editorId, VoiceType voice)
    {
        var npc = _game.Npcs.AddNew(editorId);
        npc.Voice.SetTo(voice);
        return npc;
    }

    private DialogTopic Topic(Quest quest)
    {
        var topic = new DialogTopic(_game);
        topic.Quest.SetTo(quest);
        quest.DialogTopics.Add(topic);
        return topic;
    }

    /// <summary>Writes the plugins and reads every line without a file: record, number, plugin, file name, the voice types that can say it and a file under another name.</summary>
    private List<string> Read()
    {
        _game.WriteToBinary(
            Path.Combine(_tree.Dir("game/Data"), Game.FileName), new BinaryWriteParameters { LowerRangeDisallowedHandler = new NoCheckIfLowerRangeDisallowed() });
        _dlc.WriteToBinary(_tree.Path($"game/Data/{Dlc.FileName}"));
        _tree.File("plugins.txt", "*Fallout4.esm\n*DLCCoast.esm\n");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, _tree.Path("game"), _tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.Fallout4));
        var reading = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword"))).VoiceLines();
        reading.UnreadablePlugins.ShouldBeEmpty();
        reading.Unsolved.ShouldBeEmpty();
        return
        [
            .. reading.Unvoiced.OrderBy(l => l.Response.ID).ThenBy(l => l.Number)
                .Select(l => $"{l.Response.ID:X} {l.Number} {l.Plugin} {l.FileName} [{string.Join(' ', l.VoiceTypes.Order(StringComparer.Ordinal))}] {l.OtherName}".TrimEnd()),
        ];
    }
}
