// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.VoiceSynth;
using PatchStudio.Views.Controls;
using PatchStudio.Views.VoiceSynth;
using PatchStudio.VoiceSynth;
using Shouldly;

namespace PatchStudio.Tests.VoiceSynth;

/// <summary>xVASynth layers from the Layers panel, with a server of the test's own in the place of xVASynth's.</summary>
public sealed class SynthRunnerTests
{
    private const string Talk = "Talk.esp";

    [Fact]
    public Task ALayerIsAddedWithSuggestedVoicesBuiltAndBuiltAgainForAnotherVoice() => Headless.Run(async () =>
    {
        using var modlist = new SilentModlist();
        var synth = Installed(modlist);
        var hers = modlist.Says(Talk, "Stay close.", "Piper");
        var his = modlist.Says(Talk, "Hands up.", "Bob");
        using var project = ProjectSetup.Open(modlist.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        string? kept = null;
        project.Synth = new() { Chosen = () => kept, Keep = p => kept = p, Cache = modlist.Tree.Path("cache"), Host = synth.Host };
        var picked = modlist.Tree.File("alone/xVASynth.exe");
        using var picking = project.AskProgram.RegisterHandler(context => context.SetOutput(picked));
        Action<SynthViewModel> choose = _ => { };
        using var setting = project.AskSynth.RegisterHandler(context =>
        {
            choose(context.Input);
            context.SetOutput(true);
        });
        using var making = project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(true));
        LayerRow? Found() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsSynth);
        Task Tagged(string? tag, string detail) =>
            Ui.Until(() => Found()?.Build is { } build && build.Tag == tag && build.Detail == detail, $"the tag {tag}", () => $"{Found()?.Build}; {string.Join("; ", project.Problems)}");
        byte[] Made(string voice, string file) => File.ReadAllBytes(modlist.Tree.Path($"MO2/mods/Test/{SilentModlist.PathOf(Talk, voice, file)}"));
        project.Layers.OffersSynth.ShouldBeTrue();

        await project.Layers.AddTool(ToolKind.XVaSynth).Execute().ToTask().ConfigureAwait(true);
        (kept, Found()).ShouldBe((null, null));
        project.Problems.ShouldBe([Formats.Format(Formats.SynthNotWhole, picked)]);

        picked = synth.Program;
        await project.Layers.AddSynth.Execute().ToTask().ConfigureAwait(true);
        await Tagged(Strings.LayerNotBuilt, Formats.Format(Formats.SynthDetail, 0, 2)).ConfigureAwait(true);
        kept.ShouldBe(synth.Program);
        (Found()!.CanBuild, Found()!.Retypes).ShouldBe((true, false));

        await project.Layers.Build.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(null, Formats.Format(Formats.SynthDetail, 2, 2)).ConfigureAwait(true);
        (Made("NPCFPiper", hers), Made("MaleBoston", his)).ShouldSatisfyAllConditions(
            m => m.Item1.ShouldBe(FakeVoiceSynth.Sound("f4_piper", "Stay close.")), m => m.Item2.ShouldBe(FakeVoiceSynth.Sound("f4_maleboston", "Hands up.")));

        choose = s => s.Voices.Single(v => v.Name == "MaleBoston").Voice = SynthVoiceOption.Silent;
        (await project.Layers.OpenSettingsAsync(Found()!.Id, null).ConfigureAwait(true)).ShouldBeTrue();
        await Tagged(Strings.BodySlideOutOfDate, Formats.Format(Formats.SynthDetail, 1, 1)).ConfigureAwait(true);
        await project.Layers.Build.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(null, Formats.Format(Formats.SynthDetail, 1, 1)).ConfigureAwait(true);
        File.Exists(modlist.Tree.Path($"MO2/mods/Test/{SilentModlist.PathOf(Talk, "MaleBoston", his)}")).ShouldBeFalse();
    });

    [Fact]
    public Task AVoiceGoneFromXvasynthOrNeverChosenIsToldWithoutCallingForABuild() => Headless.Run(async () =>
    {
        using var modlist = new SilentModlist();
        var synth = Installed(modlist);
        _ = modlist.Says(Talk, "Stay close.", "Piper");
        _ = modlist.Says(Talk, "Hands up.", "Bob");
        using var project = ProjectSetup.Open(modlist.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        project.Synth = new() { Chosen = () => synth.Program, Cache = modlist.Tree.Path("cache"), Host = synth.Host };
        var runner = new SynthRunner(null!, null!, null!, null!, null!, null!, null!, () => project.Synth, null!);
        var session = project.Session!;
        _ = session.AddLayer(id => new RulesLayer(id, "Voices", Core.Export.EspWriter.Id) { Settings = new VoiceChoices { Plugins = new HashSet<string> { Talk }, Voices = new Dictionary<string, string> { ["NPCFPiper"] = "f4_gone" } } });

        var state = runner.States(session).Values.ShouldHaveSingleItem();

        (state.Tag, state.Needed).ShouldBe((Strings.SynthVoicesMissing, false));
        state.Reasons.ShouldBe($"{Formats.Format(Formats.SynthAbsent, "f4_gone")}\n{Formats.Format(Formats.SynthUnset, "MaleBoston")}");
    });

    [Fact]
    public Task TheWindowSuggestsVoicesMarksStandInsAndKeepsWhatItDoesNotShow() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        using var modlist = new SilentModlist();
        var synth = Installed(modlist);
        _ = modlist.Says(Talk, "Stay close.", "Piper");
        _ = modlist.Says(Talk, "Grr.", "Hancock");
        _ = modlist.Says(Talk, "Yes.", "Player");
        _ = modlist.Says("More.esp", "Halt.", "Ann", "Bob", "Hancock");
        var session = new ProjectSession(GameData.Load(modlist.Write().Open().Source), new Project("P", null, [], []), modlist.Tree.Path("project"), []);
        var lines = ModlistVoices.Of(session.Records);
        var program = new SynthProgram(synth.Program);
        var installed = program.Voices(session.Records.Data.Source.Release);
        SynthViewModel Asked(VoiceChoices? before) => new(lines, installed, "voices", before);

        var settings = Asked(null);
        settings.Voices.Select(v => (v.Name, v.Voice?.Name, v.IsStandIn)).ShouldBe([("MaleGhoul", "MaleBoston", true), ("NPCFPiper", "Piper", false)]);
        (settings.SharedFemale?.Name, settings.SharedMale?.Name).ShouldBe(("FemaleBoston", "MaleBoston"));
        settings.Total.ShouldBe(Formats.Format(Formats.SynthTotal, 5));
        settings.SharedCount.ShouldBe(Formats.Format(Formats.SynthSharedCount, 1));

        settings.Shared = SharedLinesOption.All.Single(o => o.Value == SharedLines.None);
        settings.Total.ShouldBe(Formats.Format(Formats.SynthTotal, 2));
        settings.Many = 3;
        settings.Many = null;
        (settings.Choices.Many, settings.Voices.Count, settings.Total).ShouldBe((3, 4, Formats.Format(Formats.SynthTotal, 5)));
        settings.Player = PlayerLinesOption.All.Single(o => o.Value == PlayerLines.Male);
        settings.Voices.ShouldContain(v => v.Name == "PlayerVoiceMale01");
        settings.Voices.Single(v => v.Name == "MaleGhoul").Voice = SynthVoiceOption.Silent;
        settings.Voices.Single(v => v.Name == "MaleGhoul").IsStandIn.ShouldBeFalse();
        settings.Total.ShouldBe(Formats.Format(Formats.SynthTotalSilent, 4, 1));

        VoiceChoices before = new() { Plugins = new HashSet<string> { "talk.esp", "Gone.esp" }, Voices = new Dictionary<string, string> { ["NPCFPiper"] = "f4_gone", ["Elder"] = "f4_piper", ["MaleGhoul"] = "" }, SharedFemale = "f4_piper", SharedMale = "", Pace = 1.5 };
        settings = Asked(before);
        settings.Choices.ShouldBe(before);
        settings.Voices.Single(v => v.Name == "NPCFPiper").Voice!.Name.ShouldBe(Formats.Format(Formats.SynthVoiceGone, "f4_gone"));

        var window = new SynthWindow(settings);
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<CheckBox>().Count() == 2, "the plugins").ConfigureAwait(true);
        var tabs = window.GetVisualDescendants().OfType<TabControl>().Single();
        tabs.SelectedIndex = 1;
        await Ui.Until(() => window.GetVisualDescendants().OfType<SearchComboBox>().Count() == 2, "the voices").ConfigureAwait(true);
        tabs.SelectedIndex = 2;
        await Ui.Until(() => window.GetVisualDescendants().OfType<NumericUpDown>().Count() == 2, "the options").ConfigureAwait(true);
        settings.Choices.ShouldBe(before);
        settings.None.Execute().Subscribe();
        (settings.HasAny, settings.Voices.Count).ShouldBe((false, 0));
        settings.Choices.Voices.ShouldBe(before.Voices, ignoreOrder: true);
        errors.Logged.ShouldBeEmpty();
        window.Close();

        new SynthViewModel(lines, [], "voices", null).NoVoices.ShouldBe(Formats.Format(Formats.SynthNoVoices, "voices"));
    });

    private static FakeVoiceSynth Installed(SilentModlist modlist)
    {
        var synth = new FakeVoiceSynth(modlist.Tree);
        synth.Voice("f4_piper", "Piper");
        synth.Voice("f4_femaleboston", "FemaleBoston");
        synth.Voice("f4_maleboston", "MaleBoston");
        return synth;
    }
}
