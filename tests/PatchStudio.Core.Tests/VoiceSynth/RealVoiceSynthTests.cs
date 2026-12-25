// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;
using Mutagen.Bethesda;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;
using PatchStudio.VoiceSynth;
using Shouldly;

namespace PatchStudio.Core.Tests.VoiceSynth;

/// <summary>xVASynth itself, run as the app runs it, saying lines with every kind of voice installed.</summary>
public sealed class RealVoiceSynthTests : IDisposable
{
    private const string Talk = "Talk.esp";

    private static readonly string[] Texts = ["Watch your step in there.", "You really think that\u2019s a good idea?", "GET OUT OF HERE!", "Listen, I know how it looks. But if we walk away now, nobody is ever going to see daylight again."];

    private readonly SilentModlist _modlist = new();

    public void Dispose() => _modlist.Dispose();

    [Fact]
    public void EveryKindOfVoiceSaysItsLinesInSoundTheGameReads()
    {
        var path = Environment.GetEnvironmentVariable("XVASYNTH");
        Assert.SkipWhen(path is null, "XVASYNTH names an xVASynth.exe with Fallout 4 voices installed.");
        var program = new SynthProgram(path);
        var voices = program.Voices(GameRelease.Fallout4).DistinctBy(v => v.Kind).ToList();
        voices.ShouldNotBeEmpty();
        string[] people = ["Bob", "Ann", "Hancock"];
        string[] types = ["MaleBoston", "FemaleBoston", "MaleGhoul"];
        for (var i = 0; i < voices.Count; i++)
        {
            foreach (var text in Texts)
            {
                _ = _modlist.Says(Talk, text, people[i]);
            }
        }
        var choices = new VoiceChoices { Plugins = new HashSet<string> { Talk }, Voices = voices.Zip(types).ToDictionary(v => v.Second, v => v.First.Id) };
        var session = new ProjectSession(
            GameData.Load(_modlist.Write().Open().Source), new Project("P", null, [new RulesLayer("l", "Voices", EspWriter.Id) { Settings = choices }], [new LayerItem("l")]), _modlist.Tree.Path("project"), []);
        var mod = _modlist.Tree.Path("out");

        var outcome = new SynthBuilder(session, program, _modlist.Tree.Path("cache"), WindowsHosts.For).Build("l", mod, cancel: TestContext.Current.CancellationToken);

        (outcome.Made, outcome.Nothing.Count, outcome.Kept.Count).ShouldBe((voices.Count * Texts.Length, 0, 0));
        foreach (var type in types.Take(voices.Count))
        {
            var lengths = Directory.GetFiles(Path.Combine(mod, "Sound/Voice", Talk, type)).Order(StringComparer.Ordinal).Select(Seconds).ToList();
            TestContext.Current.TestOutputHelper?.WriteLine($"{choices.Voices[type]}: {string.Join(' ', lengths.Select(l => $"{l:f1}"))}");
            lengths[0].ShouldBeInRange(0.6, 3);
            lengths[^1].ShouldBeInRange(3, 12);
        }
    }

    // of one channel of 16-bit samples
    private static double Seconds(string file)
    {
        var sound = File.ReadAllBytes(file);
        (BinaryPrimitives.ReadInt16LittleEndian(sound.AsSpan(22)), BinaryPrimitives.ReadInt16LittleEndian(sound.AsSpan(34))).ShouldBe(((short)1, (short)16));
        return (sound.Length - 44) / 2.0 / BinaryPrimitives.ReadInt32LittleEndian(sound.AsSpan(24));
    }
}
