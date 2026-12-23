// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;

namespace PatchStudio.Tests.Support;

/// <summary>An MO2 instance over a Fallout 4 game whose people have voice types <c>FemaleBoston</c>, <c>MaleBoston</c>, <c>MaleGhoul</c> and
/// <c>NPCFPiper</c>, and the player's two, with plugins whose lines no sound file says.</summary>
public sealed class SilentModlist : IDisposable
{
    private static readonly ModKey Game = ModKey.FromFileName("Fallout4.esm");

    private readonly Fallout4Mod _game = new(Game, Fallout4Release.Fallout4);
    private readonly Dictionary<string, Npc> _people = [];
    private readonly List<(Fallout4Mod Mod, DialogTopic Topic)> _plugins = [];
    private uint _next = 0x900;

    public SilentModlist()
    {
        var (human, ghoul) = (_game.Races.AddNew("HumanRace"), _game.Races.AddNew("GhoulRace"));
        var player = new Npc(FormKey.Factory("000007:Fallout4.esm"), Fallout4Release.Fallout4) { EditorID = "Player" };
        player.Voice.SetTo(Voice("PlayerVoiceMale01"));
        player.Race.SetTo(human);
        _game.Npcs.Add(player);
        _people["Player"] = player;
        var wife = Person("SpouseFemale", "PlayerVoiceFemale01", human, female: true);
        _game.DefaultObjects.AddNew("PlayerSpouseFemale_DO").Object.SetTo(wife);
        foreach (var name in (string[])["Ann", "Beth", "Cleo"])
        {
            _ = Person(name, "FemaleBoston", human, female: true);
        }
        _ = Person("Bob", "MaleBoston", human);
        _ = Person("Bill", "MaleBoston", human);
        _ = Person("Hancock", "MaleGhoul", ghoul);
        _ = Person("Wiseman", "MaleGhoul", ghoul);
        _ = Person("Piper", "NPCFPiper", human, female: true);
    }

    public TempTree Tree { get; } = new();

    /// <summary>Adds a voice type of a person's own.</summary>
    /// <param name="name">The person's name.</param>
    /// <param name="voice">The voice type.</param>
    /// <param name="like">A person of the same race and sex.</param>
    public void Add(string name, string voice, string like)
    {
        var model = _people[like];
        _ = Person(name, voice, model.Race.TryResolve(_game.ToImmutableLinkCache()) ?? throw new ArgumentException(like, nameof(like)), (model.Flags & Npc.Flag.Female) != 0);
    }

    /// <summary>Has people say something.</summary>
    /// <param name="plugin">The plugin the line is of.</param>
    /// <param name="text">What.</param>
    /// <param name="people">Who can say it.</param>
    /// <returns>The name of its sound file.</returns>
    public string Says(string plugin, string text, params string[] people)
    {
        ArgumentNullException.ThrowIfNull(people);
        var key = ModKey.FromFileName(plugin);
        if (_plugins.Find(p => p.Mod.ModKey == key) is not { Mod: not null } said)
        {
            var mod = new Fallout4Mod(key, Fallout4Release.Fallout4);
            var quest = mod.Quests.AddNew("Talk");
            quest.Data = new QuestData();
            var topic = new DialogTopic(mod);
            topic.Quest.SetTo(quest);
            quest.DialogTopics.Add(topic);
            said = (mod, topic);
            _plugins.Add(said);
        }
        var line = new DialogResponses(new FormKey(key, _next++), Fallout4Release.Fallout4);
        line.Responses.Add(new DialogResponse { ResponseNumber = 1, Text = text });
        if (people is [var one])
        {
            line.Speaker.SetTo(_people[one]);
        }
        else
        {
            line.Conditions.AddRange(people.Select(p =>
            {
                var asked = new FunctionConditionData { Function = Condition.Function.GetIsID };
                asked.ParameterOneRecord.SetTo(_people[p].FormKey);
                return new ConditionFloat { CompareOperator = CompareOperator.EqualTo, ComparisonValue = 1, Flags = Condition.Flag.OR, Data = asked };
            }));
        }
        said.Topic.Responses.Add(line);
        return string.Create(CultureInfo.InvariantCulture, $"{line.FormKey.ID:X8}_1");
    }

    /// <summary>The path in the data folder of a line's sound file for a voice type.</summary>
    public static string PathOf(string plugin, string voice, string file) => $"Sound/Voice/{plugin}/{voice}/{file}.wav";

    public Modlist Write()
    {
        var ini = TestMo2.Instance(Tree, "+Talk\n", game: "Fallout 4");
        _game.WriteToBinary(Tree.Path("game/Data/Fallout4.esm"), new BinaryWriteParameters { LowerRangeDisallowedHandler = new NoCheckIfLowerRangeDisallowed() });
        _ = Tree.Dir("MO2/mods/Talk");
        foreach (var (mod, _) in _plugins)
        {
            mod.WriteToBinary(Tree.Path($"MO2/mods/Talk/{mod.ModKey.FileName}"));
        }
        _ = Tree.File("MO2/profiles/P/plugins.txt", string.Concat(_plugins.Select(p => $"*{p.Mod.ModKey.FileName}\n")));
        return Modlist.Discovered(new Mo2Profile(ini, "P"));
    }

    public void Dispose() => Tree.Dispose();

    private VoiceType Voice(string name) => _game.VoiceTypes.FirstOrDefault(v => v.EditorID == name) ?? _game.VoiceTypes.AddNew(name);

    private Npc Person(string name, string voice, IRaceGetter race, bool female = false)
    {
        var npc = _game.Npcs.AddNew(name);
        npc.Voice.SetTo(Voice(voice));
        npc.Race.SetTo(race);
        npc.Flags = female ? Npc.Flag.Female : 0;
        return _people[name] = npc;
    }
}
