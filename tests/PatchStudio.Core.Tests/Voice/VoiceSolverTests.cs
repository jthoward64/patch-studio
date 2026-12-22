// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;
using static PatchStudio.Core.Tests.Voice.VoiceRecords;

namespace PatchStudio.Core.Tests.Voice;

/// <summary>Which voice types can say a line, on a Skyrim modlist on disk with no voice file at all: every line someone can say is unvoiced for
/// exactly those voice types.</summary>
public sealed class VoiceSolverTests : IDisposable
{
    private static readonly ModKey Game = ModKey.FromFileName("Skyrim.esm");
    private static readonly ModKey Patch = ModKey.FromFileName("Patch.esp");

    private readonly TempTree _tree = new();
    private readonly SkyrimMod _game = new(Game, SkyrimRelease.SkyrimSE);
    private readonly VoiceType _femaleNord;
    private readonly VoiceType _maleNord;
    private readonly VoiceType _unique;
    private readonly Npc _lydia;
    private readonly Npc _ralof;
    private readonly Npc _serana;
    private readonly Quest _quest;
    private readonly DialogTopic _topic;
    private uint _next = 0x900;

    public VoiceSolverTests()
    {
        _femaleNord = NewVoice(_game, "FemaleNord", byDefault: true);
        _maleNord = NewVoice(_game, "MaleNord", byDefault: true);
        _unique = NewVoice(_game, "FemaleUnique", byDefault: false);
        _lydia = Actor(_game, "Lydia", _femaleNord, female: true);
        _ralof = Actor(_game, "Ralof", _maleNord);
        _serana = Actor(_game, "Serana", _unique, female: true);
        _quest = _game.Quests.AddNew("TalkQuest");
        _topic = Topic(_quest, "TalkTopic");
    }

    [Fact]
    public void ConditionsOnTheSpeakerNarrowWhoSaysALineThoseJoinedByOrWidenItAndThoseOnAnyoneElseOrOfAnotherKindLeaveIt()
    {
        var one = Line(If(Is(_lydia)));
        var either = Line(If(Is(_lydia), or: true), If(Is(_serana)));
        var women = Line(If(Female));
        var notHer = Line(If(Is(_lydia), holds: false));
        var nobody = Line(If(Is(_lydia)), If(Is(_lydia), holds: false));
        var target = Is(_lydia);
        target.RunOnType = Condition.RunOnType.Target;
        var onAnother = Line(If(target));
        var other = Line(If(new GetLevelConditionData()));
        var plain = Line();

        var said = Said();

        said[one].ShouldBe("FemaleNord");
        said[either].ShouldBe("FemaleNord FemaleUnique");
        said[women].ShouldBe("FemaleNord FemaleUnique");
        said[notHer].ShouldBe("FemaleUnique MaleNord");
        said.ShouldNotContainKey(nobody);
        said[onAnother].ShouldBe("FemaleNord MaleNord");
        said[other].ShouldBe("FemaleNord MaleNord");
        said[plain].ShouldBe("FemaleNord MaleNord");
    }

    [Fact]
    public void AVoiceTypeConditionNamesAVoiceTypeOrAListOfThemAndNegatedLeavesTheOtherVoiceTypesThatSpeakByDefault()
    {
        var list = _game.FormLists.AddNew("Women");
        list.Items.Add(_femaleNord);
        list.Items.Add(_unique);
        var one = Line(If(Sounds(_maleNord)));
        var listed = Line(If(Sounds(list)));
        var notMen = Line(If(Sounds(_maleNord), holds: false));

        var said = Said();

        said[one].ShouldBe("MaleNord");
        said[listed].ShouldBe("FemaleNord FemaleUnique");
        said[notMen].ShouldBe("FemaleNord");
    }

    [Fact]
    public void AnActorTakesItsVoiceAndFactionsFromItsTemplateWhenItsFlagsSayToAndItsSexFromTheWinningPlugin()
    {
        var guards = _game.Factions.AddNew("Guards");
        var guard = Actor(_game, "Guard", _maleNord);
        guard.Factions.Add(new RankPlacement { Faction = guards.ToLink(), Rank = 0 });
        var recruit = Templated(_game, "Recruit", guard, NpcConfiguration.TemplateFlag.Traits | NpcConfiguration.TemplateFlag.Factions);
        var own = Templated(_game, "Loner", guard, NpcConfiguration.TemplateFlag.Traits);
        var inFaction = Line(If(In(guards)));
        var recruits = Line(If(Is(recruit)));
        var loners = Line(If(Is(own)), If(In(guards)));
        var women = Line(If(Female));
        var patch = new SkyrimMod(Patch, SkyrimRelease.SkyrimSE);
        patch.Npcs.GetOrAddAsOverride(_lydia).Configuration.Flags = 0;

        var said = Said(patch);

        said[inFaction].ShouldBe("MaleNord");
        said[recruits].ShouldBe("MaleNord");
        said.ShouldNotContainKey(loners);
        said[women].ShouldBe("FemaleUnique");
    }

    [Fact]
    public void AQuestsDialogueConditionsItsAliasesAndTheSceneATopicIsSaidInTellWhoSpeaks()
    {
        var guarded = _game.Quests.AddNew("Guarded");
        guarded.DialogConditions.Add(If(Is(_serana)));
        var hers = Line(Topic(guarded, "GuardedTopic")).FormKey;

        var placed = new PlacedNpc(_game);
        placed.Base.SetTo(_ralof);
        var cell = new Cell(_game.GetNextFormKey(), SkyrimRelease.SkyrimSE) { EditorID = "Hall", Flags = Cell.Flag.IsInteriorCell };
        cell.Persistent.Add(placed);
        _game.Cells.Records.Add(new CellBlock
        {
            BlockNumber = 0,
            GroupType = GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new CellSubBlock { BlockNumber = 0, GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [cell] }],
        });
        var unique = new QuestAlias { ID = 1 };
        unique.UniqueActor.SetTo(_lydia);
        var forced = new QuestAlias { ID = 2 };
        forced.ForcedReference.SetTo(placed);
        var empty = new QuestAlias { ID = 3 };
        _quest.Aliases.AddRange([unique, forced, empty]);
        var uniques = Line(If(Fills(1)));
        var forcedOnes = Line(If(Fills(2)));
        var nobodys = Line(If(Fills(3)));

        var staged = Topic(_quest, "Staged");
        staged.Category = DialogTopic.CategoryEnum.Scene;
        var scene = _game.Scenes.AddNew("Play");
        var action = new SceneAction { Type = SceneAction.TypeEnum.Dialog, ActorID = 1 };
        action.Topic.SetTo(staged);
        scene.Actions.Add(action);
        var acted = Line(staged).FormKey;

        var said = Said();

        said[hers].ShouldBe("FemaleUnique");
        said[uniques].ShouldBe("FemaleNord");
        said[forcedOnes].ShouldBe("MaleNord");
        said.ShouldNotContainKey(nobodys);
        said[acted].ShouldBe("FemaleNord");
    }

    [Fact]
    public void ASharedLineIsSaidByWhoeverTheRecordsUsingItAllowAndByNobodyWhenNothingUsesItAndARecordUsingOneHasNoLinesOfItsOwn()
    {
        var shared = Topic(_quest, "Shared");
        shared.Subtype = DialogTopic.SubtypeEnum.SharedInfo;
        var used = Line(shared);
        var unused = Line(shared);
        var user = VoiceRecords.Said(_game, _topic, _next++, "Mine");
        user.ResponseData.SetTo(used);
        user.Conditions.Add(If(Is(_serana)));

        var said = Said();

        said[used.FormKey].ShouldBe("FemaleUnique");
        said.ShouldNotContainKey(unused.FormKey);
        said.ShouldNotContainKey(user.FormKey);
    }

    [Fact]
    public void APluginsLinesAreSaidByDefaultByItsOwnAndItsMastersVoiceTypesThoseOfOneEditorIdBeingOneFolder()
    {
        var patch = new SkyrimMod(Patch, SkyrimRelease.SkyrimSE);
        NewVoice(patch, "femalenord", byDefault: true);
        var topic = patch.DialogTopics.AddNew("PatchTopic");
        topic.Quest.SetTo(_quest);
        var line = VoiceRecords.Said(patch, topic, 0xA00, "Hello");

        Said(patch)[line.FormKey].ShouldBe("FemaleNord MaleNord", StringCompareShould.IgnoreCase);
    }

    public void Dispose() => _tree.Dispose();

    private DialogTopic Topic(Quest quest, string editorId)
    {
        var topic = _game.DialogTopics.AddNew(editorId);
        topic.Quest.SetTo(quest);
        return topic;
    }

    private FormKey Line(params ConditionFloat[] conditions) => Line(_topic, conditions).FormKey;

    private DialogResponses Line(DialogTopic topic, params ConditionFloat[] conditions)
    {
        var responses = VoiceRecords.Said(_game, topic, _next++, "Words");
        responses.Conditions.AddRange(conditions);
        return responses;
    }

    /// <summary>The voice types, in order, each record's line is unvoiced for with the plugins written and loaded after the game's.</summary>
    private Dictionary<FormKey, string> Said(params SkyrimMod[] plugins)
    {
        _game.WriteToBinary(Path.Combine(_tree.Dir("game/Data"), Game.FileName));
        foreach (var plugin in plugins)
        {
            plugin.WriteToBinary(_tree.Path($"game/Data/{plugin.ModKey.FileName}"));
        }
        _tree.File("plugins.txt", string.Concat(new[] { _game }.Concat(plugins).Select(p => $"*{p.ModKey.FileName}\n")));
        var data = GameData.Load(DataSource.FromGameData(GameRelease.SkyrimSE, _tree.Path("game"), _tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var reading = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword"))).VoiceLines();
        reading.Unsolved.ShouldBeEmpty();
        reading.UnreadablePlugins.ShouldBeEmpty();
        return reading.Unvoiced.ToDictionary(l => l.Response, l => string.Join(' ', l.VoiceTypes.Order(StringComparer.OrdinalIgnoreCase)));
    }
}
