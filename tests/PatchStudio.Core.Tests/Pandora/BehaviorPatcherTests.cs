// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Pandora;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Pandora;

/// <summary>Runs with Pandora itself, which brings the game's behaviors along.</summary>
public sealed class BehaviorPatcherTests : IDisposable
{
    private const string Mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
    private const string Master = "meshes/actors/character/behaviors/0_master.hkx";
    private readonly TempTree _tree = new();

    public BehaviorPatcherTests()
    {
        Variable("Mod", "one", "One", "bFromOne");
        Variable("Mod", "two", "Two", "bFromTwo");
    }

    private string Mod => _tree.Path("out");

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void PatchesThatAreOnGoIntoTheModAndANewChoiceOrAChangedPatchAsksForAnotherRun()
    {
        Assert.SkipUnless(Mounting.Works, Mounting.Missing);
        var session = Open(new() { Off = ["TWO"] });

        var log = new ToolLog();
        var outcome = Run(session, log);

        outcome.Errors.ShouldBeEmpty();
        log.Lines.ShouldContain(l => l.StartsWith("Patch 1: One", StringComparison.Ordinal));
        log.Lines.ShouldNotContain(l => l.Contains("Two", StringComparison.Ordinal));
        (Has("bFromOne"), Has("bFromTwo"), Has("bIsPandoraGenerated")).ShouldBe((true, false, true));
        Directory.Exists(Path.Combine(Mod, "Pandora_Engine")).ShouldBeFalse();
        Status(session).ShouldBe(new(new(outcome.Files, null, false), false));
        Directory.EnumerateFileSystemEntries(_tree.Path("cache/pandora")).ShouldBeEmpty();

        session.Edit(p => LayerOperations.Choose(p, "m", BehaviorPatching.Default));
        Status(session).Changed.ShouldBeTrue();
        Run(session);
        Has("bFromTwo").ShouldBeTrue();
        Status(session).Changed.ShouldBeFalse();

        Variable("Mod", "three", "Three", "bFromThree");
        Status(Open(BehaviorPatching.Default, session.Project)).Changed.ShouldBeTrue();
        File.AppendAllText(Path.Combine(Mod, Master), "x");
        Status(session).Built!.Edited.ShouldBe(Master, StringCompareShould.IgnoreCase);
        Should.Throw<ProblemException>(() => Run(session)).Problem.ShouldBeOfType<BuiltFileEdited>();
    }

    [Fact]
    public void AHelperThatIsMissingIsPandorasFailureWithTheReasonBehindIt()
    {
        var failed = Should.Throw<BehaviorFailedException>(() => BehaviorPatcher.Started(new(_tree.Path("gone"), [], _tree.Root), null, TestContext.Current.CancellationToken));

        failed.Said.ShouldNotBeEmpty();
        failed.InnerException.ShouldBeOfType<ToolFailedException>().Failure.ShouldBe(ToolFailure.DidNotStart);
    }

    [Fact]
    public void AHelperThatCrashesLeavesTheReasonAmongTheProblems()
    {
        var problems = _tree.Path("problems");

        var (exit, _) = BehaviorPatcher.Started(BehaviorPatcher.Command([_tree.Dir("data"), _tree.Dir("made"), _tree.Path("gone"), problems], _tree.Root), null, TestContext.Current.CancellationToken);

        exit.ShouldNotBe(0);
        File.ReadLines(problems).Last(l => l.Length > 0).ShouldContain(_tree.Path("gone"));
    }

    [Fact]
    public void ABrokenPatchIsToldWhileTheOthersAreApplied()
    {
        Assert.SkipUnless(Mounting.Works, Mounting.Missing);
        _tree.File($"{Mods}/Mod/Nemesis_Engine/mod/bad/info.ini", "name=Bad\nauthor=A\nsite=s\n");
        _tree.File($"{Mods}/Mod/Nemesis_Engine/mod/bad/0_master/#0106.txt", "<hkobject name=\"#0106\"></hkparam>");

        var outcome = Run(Open(BehaviorPatching.Default));

        outcome.Errors.ShouldNotBeEmpty();
        outcome.Errors.ShouldAllBe(e => !e.Contains(_tree.Root, StringComparison.Ordinal));
        Has("bFromOne").ShouldBeTrue();
    }

    [Fact]
    public void AnimationsListedForAWholeProjectAreAddedToItsSets()
    {
        Assert.SkipUnless(Mounting.Works, Mounting.Missing);
        Run(Open(BehaviorPatching.Default));
        var before = Sets();
        _tree.File($"{Mods}/Mod/Nemesis_Engine/mod/lists/info.ini", "name=Lists\nauthor=A\nsite=s\n");
        _tree.File($"{Mods}/Mod/Nemesis_Engine/mod/lists/animationsetdatasinglefile/DefaultMale.txt", "meshes\\actors\\character\\animations\\mine\\jump.hkx\n");

        Run(Open(BehaviorPatching.Default));

        Sets().ShouldBeGreaterThan(before);

        int Sets() => File.ReadLines(Path.Combine(Mod, "meshes/animationsetdatasinglefile.txt")).Count();
    }

    [Fact]
    public void AnAnimationListedForFnisReplacedInTheSameModAsksForAnotherRun()
    {
        Assert.SkipUnless(Mounting.Works, Mounting.Missing);
        const string Animations = $"{Mods}/Mod/meshes/actors/character/animations/Mine";
        _tree.File($"{Animations}/FNIS_Mine_List.txt", "");
        _tree.File($"{Animations}/jump.hkx", "old");
        var session = Open(BehaviorPatching.Default);
        Run(session);

        _tree.File($"{Animations}/jump.hkx", "replaced");

        Status(Open(BehaviorPatching.Default, session.Project)).Changed.ShouldBeTrue();
    }

    [Theory]
    [InlineData("+Mod\n+Theirs\n", true)]
    [InlineData("+Mod\n-Theirs\n", false)]
    public void ALayerStartsFromWhatTheModlistsAuthorChoseAlsoWhenTheirOutputIsTurnedOff(string modList, bool enabled)
    {
        _tree.File($"{Mods}/Theirs/pandora_engine/ActiveMods.json", """{"two":{"Priority":1,"Active":true},"one":{"Priority":2,"Active":false},"gone":{"Priority":3,"Active":false},"pandora":{"Priority":4,"Active":true}}""");
        var data = Load(modList);
        var patches = BehaviorPatches.Of(data);

        PandoraOutputs.Enabled(data.Source).ShouldBe(enabled ? ["Theirs"] : []);
        PandoraOutputs.Choose(data.Source, patches).ShouldBe((new BehaviorPatching { Off = ["one"], Order = ["two", "one"] }, "Theirs"));

        // a later version's, in the order by name
        _tree.File($"{Mods}/Theirs/pandora_engine/ActiveMods.json", """[{"code":"two","active":true,"priority":2},{"code":"one","active":true,"priority":1}]""");
        PandoraOutputs.Choose(data.Source, patches).ShouldBe((BehaviorPatching.Default, "Theirs"));
        _tree.File($"{Mods}/Theirs/pandora_engine/ActiveMods.json", "{");
        PandoraOutputs.Choose(data.Source, patches).ShouldBeNull();
    }

    [Fact]
    public void AnotherOutputInOverwriteOrAModIsWarnedOfAndStillRead()
    {
        Assert.SkipUnless(Mounting.Works, Mounting.Missing);
        Variable("Theirs", "three", "Three", "bFromThree");
        _tree.File($"{Mods}/Theirs/Pandora_Engine/PreviousOutput.txt", "");
        _tree.File($"{TestAmethyst.Skyrim}/profiles/P/overwrite/Pandora_Engine/ActiveMods.json", """{"one":{"Priority":1,"Active":false}}""");
        var data = Load("+Mod\n+Theirs\n");

        PandoraOutputs.Enabled(data.Source).ShouldBe(["Theirs", "overwrite"]);
        PandoraOutputs.Choose(data.Source, BehaviorPatches.Of(data)).ShouldBe((new BehaviorPatching { Off = ["one"] }, "overwrite"));
        var session = new ProjectSession(data, new Project("P", null, [new RulesLayer("m", "Behaviors", EspWriter.Id) { Settings = BehaviorPatching.Default }], [new LayerItem("m")]), _tree.Path("project"), []);
        Run(session);
        Has("bFromThree").ShouldBeTrue();
    }

    [Fact]
    public void PatchesAreListedByNameAsPandoraReadsThemWithItsFormatFirstAndNewOnesComeAfterTheOrder()
    {
        _tree.File($"{Mods}/Mod/Pandora_Engine/mod/uncoded/info.xml", "<mod><name>No Code</name><author>Me</author></mod>");
        _tree.File($"{Mods}/Mod/Pandora_Engine/mod/uncoded/patches/0_master.xml", "<patch />");
        _tree.File($"{Mods}/Mod/Nemesis_Engine/mod/twice/info.ini", "name=Twice\nname=Again\nauthor=A\nsite=s\n");
        _tree.File($"{Mods}/Mod/Nemesis_Engine/mod/twice/0_master/#0106.txt", "");
        _tree.File($"{Mods}/Mod/Nemesis_Engine/mod/unsaid/info.ini", "name=No Site\nauthor=A\n");
        _tree.File($"{Mods}/Mod/Nemesis_Engine/mod/one/info.ini", "name=Old One\nauthor=A\nsite=s\n");
        _tree.File($"{Mods}/Mod/Nemesis_Engine/mod/first/info.ini", "Name = A First\r\nauthor=B\r\nsite=s\r\n");
        _tree.File($"{Mods}/Mod/Pandora_Engine/mod/pandora/info.xml", Info("pandora", "Pandora Base"));

        var patches = BehaviorPatches.Of(Load("+Mod\n"));

        patches.Select(p => (p.Code, p.Name, p.Author, p.Mod)).ShouldBe([("first", "A First", "B", "Mod"), ("Default", "No Code", "Me", "Mod"), ("one", "One", "Me", "Mod"), ("two", "Two", "Me", "Mod")]);
        BehaviorPatches.Ordered(patches, new() { Order = ["two", "gone"] }).Select(p => p.Code).ShouldBe(["two", "first", "Default", "one"]);
    }

    private static string Info(string code, string name) => $"<mod code=\"{code}\"><name>{name}</name><author>Me</author><site>s</site></mod>";

    // a variable added to the game's main behavior
    private void Variable(string mod, string code, string name, string variable)
    {
        _tree.File($"{Mods}/{mod}/Pandora_Engine/mod/{code}/info.xml", Info(code, name));
        _tree.File($"{Mods}/{mod}/Pandora_Engine/mod/{code}/patches/0_master.xml", $"""
            <patch>
              <Append path="#0106/variableNames"><hkcstring>{variable}</hkcstring></Append>
              <Append path="#0107/wordVariableValues"><hkobject><hkparam name="value">0</hkparam></hkobject></Append>
              <Append path="#0108/variableInfos"><hkobject><hkparam name="role"><hkobject><hkparam name="role">ROLE_DEFAULT</hkparam><hkparam name="flags">0</hkparam></hkobject></hkparam><hkparam name="type">VARIABLE_TYPE_BOOL</hkparam></hkobject></Append>
            </patch>
            """);
    }

    private bool Has(string variable) => File.ReadAllBytes(Path.Combine(Mod, Master)).AsSpan().IndexOf(Encoding.ASCII.GetBytes(variable)) >= 0;

    private GameData Load(string modList) => GameData.Load(TestAmethyst.Profile(_tree, modList));

    private ProjectSession Open(BehaviorPatching patching, Project? project = null) => new(
        Load("+Mod\n"), project ?? new Project("P", null, [new RulesLayer("m", "Behaviors", EspWriter.Id) { Settings = patching }], [new LayerItem("m")]), _tree.Path("project"), [])
    { BuiltFolder = Directory.Exists(Mod) ? Mod : null };

    private BehaviorOutcome Run(ProjectSession session, ToolLog? log = null)
    {
        var outcome = new BehaviorPatcher(session, _tree.Path("cache")).Run("m", Mod, log, cancel: TestContext.Current.CancellationToken);
        session.Rerun("m", outcome.Step);
        return outcome;
    }

    private static BehaviorStatus Status(ProjectSession session) => BehaviorStatus.Of(session, session.Project.Layers[0]);
}
