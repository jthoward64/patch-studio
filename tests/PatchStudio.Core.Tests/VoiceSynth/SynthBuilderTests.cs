// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.LipSync;
using PatchStudio.Tools;
using PatchStudio.VoiceSynth;
using Shouldly;

namespace PatchStudio.Core.Tests.VoiceSynth;

/// <summary>Makes voice files for a modlist's silent lines into the project's mod, with a server of the test's own in the place of xVASynth's.</summary>
public sealed class SynthBuilderTests : IDisposable
{
    private const string Talk = "Talk.esp";

    private readonly SilentModlist _modlist = new();
    private readonly FakeVoiceSynth _synth;

    public SynthBuilderTests()
    {
        _synth = new(_modlist.Tree);
        _synth.Voice("f4_piper", "Piper");
        _synth.Voice("f4_femaleboston", "FemaleBoston", "FastPitch1.1");
        _synth.Voice("f4_maleboston", "MaleBoston", "FastPitch");
    }

    private static VoiceChoices Everyone { get; } = new()
    {
        Plugins = new HashSet<string> { Talk },
        Voices = new Dictionary<string, string> { ["npcfpiper"] = "f4_piper", ["FemaleBoston"] = "f4_femaleboston", ["MaleBoston"] = "f4_maleboston", ["MaleGhoul"] = "f4_maleboston" },
        SharedFemale = "f4_piper",
        SharedMale = "f4_maleboston",
    };

    private string Mod => _modlist.Tree.Path("out");

    public void Dispose() => _modlist.Dispose();

    [Fact]
    public void TheTickedPluginsLinesAreSaidOnceAndOnlyWhatChangedIsSaidAgain()
    {
        var hers = _modlist.Says(Talk, "(sighs) Hi, <Alias=Player>. [quietly] Stay close.", "Piper");
        var his = _modlist.Says(Talk, "Hands up", "Bob");
        _ = _modlist.Says(Talk, "...", "Bob");
        _ = _modlist.Says("Other.esp", "Unticked", "Bob");
        var session = Open(Everyone);

        Build(session).ShouldBe((2, 0));
        Files().ShouldBe([(Talk, "MaleBoston", his), (Talk, "NPCFPiper", hers)]);
        Said("NPCFPiper", hers).ShouldBe(FakeVoiceSynth.Sound("f4_piper", "Hi,. Stay close."));
        Build(session).ShouldBe((0, 0));

        Choose(session, Everyone with { Voices = new Dictionary<string, string>(Everyone.Voices) { ["MaleBoston"] = "f4_femaleboston" } });
        Status(session).Missing.ShouldBe(1);
        Build(session).ShouldBe((1, 0));
        Said("MaleBoston", his).ShouldBe(FakeVoiceSynth.Sound("f4_femaleboston", "Hands up"));

        _synth.Said.Clear();
        Choose(session, Everyone with { Pace = 1.25 });
        Build(session).ShouldBe((2, 0));
        _synth.Said.Select(s => s.Pace).ShouldBe([1.25, 1.25]);

        Choose(session, Everyone with { Pace = 1.25, Plugins = new HashSet<string> { "OTHER.esp" } });
        (Status(session).Missing, Status(session).Gone.Count).ShouldBe((1, 2));
        Build(session).ShouldBe((1, 0));
        Files().Count.ShouldBe(1);
    }

    [Fact]
    public void ALineManyVoiceTypesCanSayIsLeftOutOrSaidByTwoOrByEachAsTheLayerSays()
    {
        var line = _modlist.Says(Talk, "Halt", "Ann", "Bob", "Hancock");
        var session = Open(Everyone);

        Build(session).ShouldBe((3, 0));
        _synth.Said.Select(s => s.Voice).Order(StringComparer.Ordinal).ShouldBe(["f4_maleboston", "f4_piper"]);
        Said("MaleGhoul", line).ShouldBe(Said("MaleBoston", line));

        _synth.Said.Clear();
        Choose(session, Everyone with { Shared = SharedLines.EachVoice });
        Build(session).ShouldBe((1, 0));
        _synth.Said.Select(s => s.Voice).ShouldBe(["f4_femaleboston"]);

        Choose(session, Everyone with { Shared = SharedLines.None });
        Build(session).ShouldBe((0, 0));
        Files().ShouldBeEmpty();

        Choose(session, Everyone with { Shared = SharedLines.None, Many = 3 });
        Status(session).Files.ShouldBe(3);
    }

    [Fact]
    public void AFileAskedForLaterThatSaysWhatOneMadeBeforeDoesIsACopyOfIt()
    {
        var line = _modlist.Says(Talk, "Halt", "Bob", "Hancock");
        var one = Everyone with { Voices = new Dictionary<string, string> { ["MaleBoston"] = "f4_maleboston" } };
        var session = Open(one);
        Build(session).ShouldBe((1, 0));

        Choose(session, Everyone);
        Build(session).ShouldBe((1, 0));

        _synth.Said.Count.ShouldBe(1);
        Said("MaleGhoul", line).ShouldBe(Said("MaleBoston", line));
    }

    [Fact]
    public void ALipDataLayerMakesItForTheFilesMadeHereAndAgainForThoseThatChange()
    {
        var hers = _modlist.Says(Talk, "Stay close", "Piper");
        var his = _modlist.Says(Talk, "Hands up (angry)", "Bob");
        var sound = 3;
        _synth.Makes = (_, _) => SpokenModlist.Sound(sound);
        var session = Open(Everyone);
        _ = session.AddLayer(id => new RulesLayer(id, "Lips", EspWriter.Id) { Settings = new LipChoices { Own = true } });
        var lips = session.Project.Layers.Single(l => l.Settings is LipChoices).Id;
        var generator = new LipProgram(FakeLipGenerator.Write(_modlist.Tree));
        int Speak() => new LipBuilder(session, generator, _modlist.Tree.Path("lips"), f => new ShellHost(f)).Build(lips, Mod, cancel: TestContext.Current.CancellationToken).Made;
        byte[] Lip(string voice, string line) => File.ReadAllBytes(Path.ChangeExtension(Path.Combine(Mod, SilentModlist.PathOf(Talk, voice, line)), ".lip"));

        (LipStatus.OwnFiles(session), LipStatus.Of(session)[lips].Files).ShouldBe((0, 0));
        Build(session).ShouldBe((2, 0));
        (LipStatus.OwnFiles(session), LipStatus.Of(session)[lips].Missing).ShouldBe((2, 2));
        Speak().ShouldBe(2);
        Lip("NPCFPiper", hers).ShouldBe(SpokenModlist.Lip(3));
        File.ReadAllLines(_modlist.Tree.Path("seen/texts")).Order(StringComparer.Ordinal).ShouldBe(["Hands up", "Stay close"]);
        (Speak(), Status(session).Missing).ShouldBe((0, 0));

        sound = 5;
        Choose(session, Everyone with { Voices = new Dictionary<string, string>(Everyone.Voices) { ["MaleBoston"] = "f4_piper", ["npcfpiper"] = "" } });
        Build(session).ShouldBe((1, 0));
        (LipStatus.Of(session)[lips].Missing, LipStatus.Of(session)[lips].Gone.Count).ShouldBe((1, 1));
        Speak().ShouldBe(1);
        Lip("MaleBoston", his).ShouldBe(SpokenModlist.Lip(5));
        Directory.EnumerateFiles(Mod, "*.lip", SearchOption.AllDirectories).Count().ShouldBe(1);
    }

    [Fact]
    public void ThePlayersLinesAreMadeOnlyForTheVoicesAskedFor()
    {
        _ = _modlist.Says(Talk, "What do you need?", "Player");
        _ = _modlist.Says(Talk, "Nothing", "SpouseFemale");
        var choices = Everyone with { Voices = new Dictionary<string, string> { ["PlayerVoiceMale01"] = "f4_maleboston", ["PlayerVoiceFemale01"] = "f4_piper" } };
        var session = Open(choices);

        ModlistVoices.Of(session.Records).Plugins.Select(p => (p.Lines, p.Player)).ShouldBe([(2, 2)]);
        foreach (var (player, files) in new[] { (PlayerLines.None, 0), (PlayerLines.Female, 2), (PlayerLines.Male, 1), (PlayerLines.Both, 3) })
        {
            Choose(session, choices with { Player = player });
            Status(session).Files.ShouldBe(files, $"{player}");
        }
    }

    [Fact]
    public void ALineNothingComesOfIsToldAndOneThatEndsTheServerDoesNotKeepTheRestFromBeingSaid()
    {
        for (var i = 0; i < 5; i++)
        {
            _ = _modlist.Says(Talk, $"Line {i}", "Bob");
        }
        _ = _modlist.Says(Talk, FakeVoiceSynth.Mute, "Bob");
        _ = _modlist.Says(Talk, FakeVoiceSynth.Crash, "Bob");
        _ = _modlist.Says(Talk, "The last", "Bob");
        var session = Open(Everyone);

        var log = new ToolLog();
        Build(session, log: log).ShouldBe((6, 2));
        log.Lines.Count.ShouldBe(8);
        log.Lines.ShouldContain("Said MaleBoston: The last");
        log.Lines.ShouldContain($"Failed MaleBoston: {FakeVoiceSynth.Mute}");

        _synth.Started.ShouldBe(2);
        (Status(session).Missing, Status(session).Nothing).ShouldBe((0, 2));
    }

    [Fact]
    public void WhenNothingComesOfAnyOfManyItStopsAndTheyAreTriedAgain()
    {
        for (var i = 0; i < 12; i++)
        {
            _ = _modlist.Says(Talk, $"{FakeVoiceSynth.Mute} {i}", "Bob");
        }
        var session = Open(Everyone);

        Status(session).Missing.ShouldBe(12);

        Should.Throw<SynthFailedException>(() => Build(session)).Failure.ShouldBe(SynthFailure.NothingMade);

        Status(session).Missing.ShouldBe(12);
    }

    [Fact]
    public void StoppedMidwayItKeepsWhatWasSaid()
    {
        for (var i = 0; i < 30; i++)
        {
            _ = _modlist.Says(Talk, $"Line {i}", "Bob");
        }
        var session = Open(Everyone);
        using var cancel = new CancellationTokenSource();
        var said = 0;
        _synth.Before = () =>
        {
            if (Interlocked.Increment(ref said) == 8)
            {
                cancel.Cancel();
            }
        };

        _ = Should.Throw<OperationCanceledException>(() => Build(session, cancel.Token));

        Files().Count.ShouldBeInRange(1, 8);
        Status(session).Missing.ShouldBe(30 - Files().Count);
        _synth.Before = null;
        _ = Build(session);
        Files().Count.ShouldBe(30);
    }

    [Fact]
    public void SeveralRunAtOnceWhereEachHasItsOwnPortAndWithoutThatOneRunsUnlessThePortIsTaken()
    {
        for (var i = 0; i < 60; i++)
        {
            _ = _modlist.Says(Talk, $"Line {i}", i % 2 == 0 ? "Bob" : "Ann");
        }
        var session = Open(Everyone);
        _synth.PortTaken = true;
        Should.Throw<SynthFailedException>(() => Build(session)).Failure.ShouldBe(SynthFailure.PortTaken);

        (_synth.PortTaken, _synth.Several) = (false, true);
        Build(session).ShouldBe((60, 0));

        _synth.Said.Select(s => s.Text).Distinct().Count().ShouldBe(60);
        _synth.Started.ShouldBeInRange(1, 7);
    }

    [Fact]
    public void AVoiceNoLongerInstalledIsNamedAndWhatItSaidStays()
    {
        _ = _modlist.Says(Talk, "Hi", "Piper");
        var session = Open(Everyone);
        Build(session).ShouldBe((1, 0));
        File.Delete(_modlist.Tree.Path("apps/xVASynth/resources/app/models/fallout4/f4_piper.pt"));

        (Status(session).Absent.ShouldHaveSingleItem(), Status(session).Gone.Count, Status(session).Files).ShouldBe(("f4_piper", 0, 0));
        Build(session).ShouldBe((0, 0));
        Files().Count.ShouldBe(1);
    }

    [Fact]
    public void ALayersChoicesAreSavedAndReadBack()
    {
        foreach (var choices in new[]
        {
            VoiceChoices.None,
            Everyone with { Shared = SharedLines.EachVoice, Many = 7, Player = PlayerLines.Both, Pace = 0.85, SharedMale = null, Voices = new Dictionary<string, string> { ["Odd & <type>"] = "", ["A"] = "b" } },
        })
        {
            var folder = _modlist.Tree.Path(Guid.NewGuid().ToString("N"));
            var project = new Project("P", null, [new RulesLayer("l", "Voices", EspWriter.Id) { Settings = choices }], [new LayerItem("l")]);
            ProjectFolder.Create(folder, project);

            var read = ProjectFolder.Load(folder).Unwrap().Project;

            read.SameAs(project).ShouldBeTrue();
            (read.Layers[0].Settings, read.Layers[0].Tool, read.Layers[0].Builds, read.Layers[0].TakesEdits).ShouldBe((choices, Contract.Projects.ToolKind.XVaSynth, true, false));
        }
        (Everyone with { Many = 3 }).ShouldNotBe(Everyone);
        (Everyone with { Plugins = new HashSet<string> { "TALK.ESP" } }).ShouldBe(Everyone);
    }

    private SynthStatus Status(ProjectSession session) =>
        SynthStatus.Of(session, new SynthProgram(_synth.Program).Voices(session.Records.Data.Source.Release))["l"];

    private static void Choose(ProjectSession session, VoiceChoices choices) => session.Edit(p => LayerOperations.Choose(p, "l", choices));

    private ProjectSession Open(VoiceChoices choices) => new(
        GameData.Load(_modlist.Write().Open().Source), new Project("P", null, [new RulesLayer("l", "Voices", EspWriter.Id) { Settings = choices }], [new LayerItem("l")]), _modlist.Tree.Path("project"), []);

    private (int Made, int Nothing) Build(ProjectSession session, CancellationToken? cancel = null, ToolLog? log = null)
    {
        var outcome = new SynthBuilder(session, new(_synth.Program), _modlist.Tree.Path("cache"), _synth.Host).Build("l", Mod, log: log, cancel: cancel ?? TestContext.Current.CancellationToken);
        outcome.Kept.ShouldBeEmpty();
        return (outcome.Made, outcome.Nothing.Count);
    }

    private byte[] Said(string voice, string file) => File.ReadAllBytes(Path.Combine(Mod, SilentModlist.PathOf(Talk, voice, file)));

    private List<(string Plugin, string Voice, string File)> Files() => !Directory.Exists(Path.Combine(Mod, "Sound")) ? [] :
    [
        .. Directory.EnumerateFiles(Path.Combine(Mod, "Sound"), "*.wav", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/').Split('/'))
            .Select(f => (f[^3], f[^2], Path.GetFileNameWithoutExtension(f[^1]))).Order(),
    ];
}
