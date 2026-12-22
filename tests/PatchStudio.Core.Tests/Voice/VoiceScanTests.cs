// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;
using static PatchStudio.Core.Tests.Voice.VoiceRecords;

namespace PatchStudio.Core.Tests.Voice;

/// <summary>Spoken lines no sound file is given for, on a Skyrim modlist on disk.</summary>
public sealed class VoiceScanTests : IDisposable
{
    private static readonly ModKey Game = ModKey.FromFileName("Skyrim.esm");
    private static readonly ModKey Talk = ModKey.FromFileName("Talk.esp");

    private readonly TempTree _tree = new();

    [Fact]
    public void ALineIsUnvoicedWhenNoVoiceTypeHasItsFileUnderThePluginDefiningItsRecordAndPartlyVoicedWhenOnlySomeDo()
    {
        var game = new SkyrimMod(Game, SkyrimRelease.SkyrimSE);
        var female = NewVoice(game, "FemaleNord", byDefault: true);
        NewVoice(game, "MaleNord", byDefault: true);
        var unique = NewVoice(game, "FemaleUnique", byDefault: false);
        var lydia = game.Npcs.AddNew("Lydia");
        lydia.Voice.SetTo(female);
        var serana = game.Npcs.AddNew("Serana");
        serana.Voice.SetTo(unique);
        var quest = game.Quests.AddNew("TalkQuest");
        var topic = game.DialogTopics.AddNew("TalkTopic");
        topic.Quest.SetTo(quest);
        var hers = Said(game, topic, 0x900, "Hello", "");
        hers.Speaker.SetTo(lydia);
        var anyones = Said(game, topic, 0x901, "Halt");
        var silent = Said(game, topic, 0x902, "Aah");
        silent.Responses[0].Sound.SetTo(game.SoundDescriptors.AddNew("Scream"));
        game.WriteToBinary(Path.Combine(_tree.Dir("game/Data"), Game.FileName));

        var talk = new SkyrimMod(Talk, SkyrimRelease.SkyrimSE);
        var talkQuest = talk.Quests.AddNew("ALongQuestName");
        var talkTopic = talk.DialogTopics.AddNew("AVeryLongTopicName");
        talkTopic.Quest.SetTo(talkQuest);
        var seranas = Said(talk, talkTopic, 0xA00, "One", "Two");
        seranas.Speaker.SetTo(serana);
        var added = talk.DialogTopics.GetOrAddAsOverride(topic);
        added.Responses.Clear();
        var lydias = Said(talk, added, 0xA01, "More");
        lydias.Speaker.SetTo(lydia);
        var renamed = Said(talk, added, 0xA02, "Again");
        renamed.Speaker.SetTo(lydia);
        talk.WriteToBinary(_tree.Path($"game/Data/{Talk.FileName}"));

        _tree.File("game/Data/Sound/Voice/Skyrim.esm/FemaleNord/TalkQuest_TalkTopic_00000900_1.fuz");
        _tree.File("game/Data/sound/voice/skyrim.esm/femalenord/talkquest_talktopic_00000901_1.WAV");
        _tree.File("game/Data/Sound/Voice/Talk.esp/FemaleUnique/ALongQuest_AVeryLongTopicN_00000A00_2.xwm");
        _tree.File("game/Data/Sound/Voice/Talk.esp/FemaleUnique/ALongQuest_AVeryLongTopicN_00000A00_1.lip");
        _tree.File("game/Data/Sound/Voice/Talk.esp/FemaleNord/OldQuest_OldTopic_00000A02_1.fuz");
        _tree.File("game/Data/Sound/Voice/Talk.esp/FemaleNord/OldQuest_OldTopic_00000A02_2.fuz");
        _tree.File("plugins.txt", "*Skyrim.esm\n*Talk.esp\n");

        var data = GameData.Load(DataSource.FromGameData(GameRelease.SkyrimSE, _tree.Path("game"), _tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var reading = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword"))).VoiceLines();

        reading.UnreadablePlugins.ShouldBeEmpty();
        reading.Unsolved.ShouldBeEmpty();
        reading.Lines.ShouldBe(6);
        reading.PartlyVoiced.ShouldBe(new Dictionary<ModKey, int> { [Game] = 1 });
        reading.Unvoiced.Select(Shown).ShouldBe(
        [
            $"{seranas.FormKey} 1 Talk.esp ALongQuest_AVeryLongTopicN_00000A00_1 [FemaleUnique] ",
            $"{lydias.FormKey} 1 Talk.esp TalkQuest_TalkTopic_00000A01_1 [FemaleNord] ",
            $"{renamed.FormKey} 1 Talk.esp TalkQuest_TalkTopic_00000A02_1 [FemaleNord] Sound/Voice/Talk.esp/FemaleNord/OldQuest_OldTopic_00000A02_1.fuz",
        ]);
    }

    [Fact]
    public void ActorsAndLeveledListsThatReachThemselvesAreNamedAndReadWithoutTheLinkThatClosesTheLoop()
    {
        var game = new SkyrimMod(Game, SkyrimRelease.SkyrimSE);
        var male = NewVoice(game, "MaleNord", byDefault: false);
        var nord = game.Npcs.AddNew("Nord");
        nord.Voice.SetTo(male);
        var guards = game.LeveledNpcs.AddNew("Guards");
        guards.Entries = [Entry(guards), Entry(nord)];
        var guard = Templated(game, "Guard", guards);
        var first = Templated(game, "FirstTwin", guard);
        var second = Templated(game, "SecondTwin", first);
        first.Template.SetTo(second);
        var quest = game.Quests.AddNew("TalkQuest");
        var topic = game.DialogTopics.AddNew("TalkTopic");
        topic.Quest.SetTo(quest);
        var guards1 = Said(game, topic, 0x900, "Stop");
        guards1.Speaker.SetTo(guard);
        game.WriteToBinary(Path.Combine(_tree.Dir("game/Data"), Game.FileName));
        _tree.File("plugins.txt", "*Skyrim.esm\n");

        var data = GameData.Load(DataSource.FromGameData(GameRelease.SkyrimSE, _tree.Path("game"), _tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var reading = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword"))).VoiceLines();

        reading.Looping.Count.ShouldBe(2);
        reading.Looping.ShouldContain(guards.FormKey);
        reading.Looping.Intersect([first.FormKey, second.FormKey]).Count().ShouldBe(1);
        reading.Unsolved.ShouldBeEmpty();
        reading.Unvoiced.Select(Shown).ShouldBe([$"{guards1.FormKey} 1 Skyrim.esm TalkQuest_TalkTopic_00000900_1 [MaleNord] "]);
    }

    public void Dispose() => _tree.Dispose();

    private static string Shown(UnvoicedLine line) =>
        $"{line.Response} {line.Number} {line.Plugin} {line.FileName} [{string.Join(' ', line.VoiceTypes)}] {line.OtherName}";
}
