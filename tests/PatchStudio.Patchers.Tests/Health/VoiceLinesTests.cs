// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using Shouldly;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Health;

public sealed class VoiceLinesTests
{
    private static readonly ModKey Base = ModKey.FromFileName("Skyrim.esm");
    private static readonly ModKey Follower = ModKey.FromFileName("Follower.esp");
    private static readonly FormKey Hello = new(Follower, 0x800);
    private static readonly FormKey Bye = new(Follower, 0x801);
    private static readonly FormKey Halt = new(Base, 0x10);
    private static readonly string[] Many = ["MaleNord", "FemaleNord", "MaleOrc", "FemaleOrc", "MaleElf", "FemaleElf", "MaleGuard"];

    private static readonly UnvoicedLine[] Unvoiced =
    [
        new(Hello, 1, Follower, "Quest_Hello_00000800_1", ["FollowerVoice"], null),
        new(Hello, 2, Follower, "Quest_Hello_00000800_2", ["FollowerVoice", "FemaleNord"], null),
        new(Bye, 1, Follower, "Quest_Bye_00000801_1", ["FollowerVoice"], "Sound/Voice/Follower.esp/FollowerVoice/Old_Bye_00000801_1.fuz"),
        new(Halt, 1, Base, "Guards_Halt_00000010_1", Many, null),
    ];

    [Fact]
    public void EachPluginIsAWarningForItsLinesWithoutAFileNamingTheirVoiceTypesAndAnotherForFilesUnderAnotherName()
    {
        var result = Run(new(Unvoiced, new Dictionary<ModKey, int>(), new Dictionary<ModKey, int>(), 9, [], [], []));

        (result.Level, result.Text).ShouldBe((HealthLevel.Warning, "Some spoken lines have no voice file, so the game plays them silent."));
        result.Findings.Select(f => (f.Level, f.Code, ((PatcherText)f.Problem).Text)).ShouldBe(
        [
            (HealthLevel.Warning, "NoFile", "2 lines of Follower.esp have no voice file. Voice types: FollowerVoice, FemaleNord."),
            (HealthLevel.Warning, "NoFile", "1 lines of Skyrim.esm have no voice file. Voice types: FemaleElf, FemaleNord, FemaleOrc, MaleElf, MaleGuard and 2 more."),
            (HealthLevel.Warning, "OtherName",
                "1 lines of Follower.esp have a voice file under a name the game does not look for, such as Sound/Voice/Follower.esp/FollowerVoice/Old_Bye_00000801_1.fuz where it looks for Quest_Bye_00000801_1."),
        ]);
        result.Findings.Select(f => f.Subjects).ShouldBe(
        [
            [new PluginSubject(Follower), new RecordSubject(Hello, "DialogResponses")],
            [new PluginSubject(Base), new RecordSubject(Halt, "DialogResponses")],
            [new PluginSubject(Follower), new RecordSubject(Bye, "DialogResponses")],
        ]);
    }

    [Fact]
    public void PartlyVoicedLinesFilesWithoutLipDataLoopsUnsolvedRecordsAndUnreadablePluginsAreInformationBesideAnAllClear()
    {
        var result = Run(new([], new Dictionary<ModKey, int> { [Base] = 3, [Follower] = 1 }, new Dictionary<ModKey, int> { [Follower] = 2 }, 9, [Bye], [Follower], [Halt, Hello]));

        (result.Level, result.Text).ShouldBe((HealthLevel.Info, "No spoken line is without a voice file."));
        result.Findings.Select(f => (f.Level, f.Code, ((PatcherText)f.Problem).Text)).ShouldBe(
        [
            (HealthLevel.Info, "PartlyVoiced", "1 lines of Follower.esp have a voice file for some of the voice types that can say them and none for the others."),
            (HealthLevel.Info, "PartlyVoiced", "3 lines of Skyrim.esm have a voice file for some of the voice types that can say them and none for the others."),
            (HealthLevel.Info, "WithoutLip", "2 voice files for lines of Follower.esp have no lip data, so the speaker's mouth does not move."),
            (HealthLevel.Info, "Looping", $"{Halt}, {Hello} reach themselves through templates or leveled list entries, so the check reads them without the link that closes the loop."),
            (HealthLevel.Info, "Unsolved", "The check could not work out who speaks 1 dialogue records, so it leaves their lines out."),
            (HealthLevel.Info, "PluginsUnreadable", "Dialogue, quests or actors in Follower.esp cannot be read, so the check takes a lower plugin's version of those records instead."),
        ]);
        result.Findings.Select(f => f.Subjects).ShouldBe(
        [
            [new PluginSubject(Follower)], [new PluginSubject(Base)], [new PluginSubject(Follower)], [new PluginSubject(Base), new PluginSubject(Follower)],
            [new RecordSubject(Bye, "DialogResponses")], [new PluginSubject(Follower)],
        ]);
    }

    [Fact]
    public void FilesWithoutLipDataOfferALayerThatMakesItUntilThereIsOne()
    {
        VoiceReading reading = new([], new Dictionary<ModKey, int>(), new Dictionary<ModKey, int> { [Follower] = 2 }, 9, [], [], []);

        Run(reading).Findings.ShouldHaveSingleItem().Action.ShouldBe(new AddToolLayer(ToolKind.LipGenerator));
        Run(reading, new ProjectLayer("l", "LipGenerator", "esp", true, GeneratorKind.Tool, ToolKind.LipGenerator)).Findings.ShouldHaveSingleItem().Action.ShouldBeNull();
    }

    [Fact]
    public void LinesWithoutAFileOfferALayerThatMakesThemForFallout4UntilThereIsOne()
    {
        VoiceReading reading = new([Unvoiced[0]], new Dictionary<ModKey, int>(), new Dictionary<ModKey, int>(), 9, [], [], []);
        var fallout = new TestModlist(GameRelease.Fallout4, new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4));

        Run(reading).Findings.ShouldHaveSingleItem().Action.ShouldBeNull();
        RunOn(new Speaking(reading, fallout)).Findings.ShouldHaveSingleItem().Action.ShouldBe(new AddToolLayer(ToolKind.XVaSynth));
        RunOn(new Speaking(reading, fallout), new ProjectLayer("l", "xVASynth", "esp", true, GeneratorKind.Tool, ToolKind.XVaSynth)).Findings.ShouldHaveSingleItem().Action.ShouldBeNull();
    }

    [Fact]
    public void WithEveryLineVoicedItIsOk()
    {
        var clean = Run(new([], new Dictionary<ModKey, int>(), new Dictionary<ModKey, int>(), 9, [], [], []));

        (clean.Level, clean.Findings.Count, clean.Text).ShouldBe((HealthLevel.Ok, 0, "No spoken line is without a voice file."));
    }

    private static HealthResult Run(VoiceReading reading, params ProjectLayer[] layers) =>
        RunOn(new Speaking(reading, new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(Base, Skyrim.SkyrimRelease.SkyrimSE))), layers);

    private static HealthResult RunOn(Speaking modlist, params ProjectLayer[] layers)
    {
        var check = BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "voices");
        (check.Live, check.Info.Thorough).ShouldBe((false, true));
        return check.RunNamed(new HealthAsk(modlist, new FakeMachine(), new FakeProject(layers)));
    }

    private sealed class Speaking(VoiceReading reading, TestModlist modlist)
        : ForwardedModlist(modlist)
    {
        public override VoiceReading VoiceLines() => reading;
    }
}
