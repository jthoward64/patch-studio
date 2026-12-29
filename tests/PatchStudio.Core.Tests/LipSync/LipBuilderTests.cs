// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Voice;
using PatchStudio.LipSync;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.LipSync;

/// <summary>Makes lip data for a modlist's voice files into the project's mod, with a script in the place of LipGenerator.</summary>
public sealed class LipBuilderTests : IDisposable
{
    private readonly SpokenModlist _modlist = new();

    private IReadOnlyList<string> _failed = [];

    private string Mod => _modlist.Tree.Path("out");

    public void Dispose() => _modlist.Dispose();

    [Fact]
    public void TheTickedModsFilesGetLipDataOnceAndOnlyWhatChangedIsMadeAgain()
    {
        _modlist.Voice("Talk", "nick", 1, 3, ".fuz");
        _modlist.Voice("Talk", "nick", 2, 5, ".xwm");
        _modlist.Voice("Other", "nick", 3, 7, ".xwm");
        var session = Open("Talk");

        Build(session).ShouldBe((2, 0));
        Files().ShouldBe(["nick/00000900_1.fuz", "nick/00000900_2.lip"], StringComparer.OrdinalIgnoreCase);
        FuzFile.Join(SpokenModlist.Lip(3), SpokenModlist.Sound(3)).ShouldBe(File.ReadAllBytes(PathOf("nick/00000900_1.fuz")));
        File.ReadAllBytes(PathOf("nick/00000900_2.lip")).ShouldBe(SpokenModlist.Lip(5));
        Build(session).ShouldBe((0, 0));

        _modlist.Voice("Talk", "nick", 2, 9, ".xwm");
        Status(session).Missing.ShouldBe(1);
        Build(session).ShouldBe((1, 0));
        File.ReadAllBytes(PathOf("nick/00000900_2.lip")).ShouldBe(SpokenModlist.Lip(9));

        Choose(session, "Other");
        (Status(session).Missing, Status(session).Gone.Count).ShouldBe((1, 2));
        Build(session).ShouldBe((1, 0));
        Files().ShouldBe(["nick/00000900_3.lip"], StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void AFileThatGivesNothingIsToldAndNotTriedAgainUntilItChanges()
    {
        _modlist.Voice("Talk", "nick", 1, 3, ".xwm");
        _modlist.Voice("Talk", "nick", 2, null, ".xwm");
        var session = Open("Talk");
        var log = new ToolLog();

        Build(session, log: log).ShouldBe((1, 1));
        var line = log.Lines.ShouldHaveSingleItem();
        line.ShouldStartWith("No lip data: ");
        line.ShouldEndWith("00000900_2.xwm", Case.Insensitive);
        (Status(session).Missing, Status(session).Nothing, Status(session).Files).ShouldBe((0, 1, 2));
        Build(session).ShouldBe((0, 0));

        _modlist.Voice("Talk", "nick", 2, 4, ".xwm");
        Build(session).ShouldBe((1, 0));
        Status(session).Nothing.ShouldBe(0);
    }

    [Fact]
    public void AFileLipGeneratorFailsOnIsToldAndTriedAgainByTheNextBuild()
    {
        _modlist.Voice("Talk", "nick", 1, 3, ".xwm");
        _modlist.Voice("Talk", "nick", 2, 5, ".xwm");
        _modlist.Tree.File("seen/broken", "Line 2");
        var session = Open("Talk");

        var log = new ToolLog();
        Build(session, log: log).ShouldBe((1, 0));

        var failed = _failed.ShouldHaveSingleItem();
        failed.ShouldEndWith("00000900_2.xwm", Case.Insensitive);
        log.Lines.ShouldBe([$"Failed: {failed}"]);
        (Status(session).Missing, Status(session).Nothing).ShouldBe((1, 0));
        File.Delete(_modlist.Tree.Path("seen/broken"));
        Build(session).ShouldBe((1, 0));
        _failed.ShouldBeEmpty();
        Status(session).Missing.ShouldBe(0);
    }

    [Fact]
    public void FilesNoProgramRanForAreMadeByTheNextBuild()
    {
        _modlist.Voice("Talk", "nick", 1, 3, ".xwm");
        _modlist.Voice("Talk", "nick", 2, 5, ".xwm");
        var session = Open("Talk");

        Build(session, host: f => new HalfHost(f)).Nothing.ShouldBe(0);

        _failed.Count.ShouldBe(1);
        Status(session).Missing.ShouldBe(1);
        Build(session).ShouldBe((1, 0));
    }

    [Fact]
    public void WhenNothingComesOfAnyOfManyItStopsAndTheyAreTriedAgain()
    {
        for (var line = 1; line <= 12; line++)
        {
            _modlist.Voice("Talk", "nick", line, null, ".xwm");
        }
        var session = Open("Talk");

        Should.Throw<LipFailedException>(() => Build(session)).Failure.ShouldBe(LipFailure.NothingMade);

        Status(session).Missing.ShouldBe(12);
    }

    [Fact]
    public void WhatIsMadeFollowsTheMouthsOfTheSpeakersAndWhatCannotBeMadeIsCounted()
    {
        _modlist.Own("human", 0xD);
        _modlist.Own("assaultron", 0x9);
        _modlist.Own("protectron", 0x9);
        _modlist.Own("protectron", 0xD, line: 2);
        _modlist.Own("handy", 0x8);
        _modlist.Own("dog", null);
        foreach (var voice in new[] { "human", "assaultron", "protectron", "handy", "dog", "mods own" })
        {
            _modlist.Voice("Talk", voice, 1, 3, ".xwm");
        }
        _modlist.Voice("Talk", "human", SpokenModlist.Wordless, 3, ".xwm");
        var session = Open("Talk");
        var talk = ModlistLips.Of(session.Records.Data).Mods.Single(m => m.Name == "Talk");

        (talk.Files, talk.LeftOut, talk.IsGame).ShouldBe((4, 3, false));
        Build(session).ShouldBe((4, 0));
        Files().ShouldBe(["assaultron/00000900_1.lip", "human/00000900_1.lip", "mods own/00000900_1.lip", "protectron/00000900_1.lip"], StringComparer.OrdinalIgnoreCase);
        LayoutOf("assaultron").ShouldBe(LipLayout.Shapes);
        LayoutOf("human").ShouldBe(LipLayout.Sounds);
        LayoutOf("protectron").ShouldBe(LipLayout.Sounds);
        LayoutOf("mods own").ShouldBe(LipLayout.Sounds);
        _modlist.Tree.Lines("seen/texts").Distinct().ShouldBe(["Line 1"]);
    }

    [Fact]
    public void TheGamesOwnFilesAreAModOfTheirOwnAndTwoLayersShareNone()
    {
        _modlist.Voice(null, "nick", 1, 3, ".xwm");
        _modlist.Voice("Talk", "nick", 2, 5, ".xwm");
        var session = Open("Talk");
        ModlistLips.Of(session.Records.Data).Mods.Select(m => (m.Name, m.IsGame)).ShouldBe([("Talk", false), ("Data", true)]);

        session.Edit(p => p with { Layers = [.. p.Layers, new RulesLayer("m", "More", EspWriter.Id) { Settings = Choices("talk", "Data") }], Stack = [.. p.Stack, new LayerItem("m")] });

        LipStatus.Of(session).ToDictionary(s => s.Key, s => s.Value.Files).ShouldBe(new Dictionary<string, int> { ["l"] = 1, ["m"] = 1 }, ignoreOrder: true);
        Build(session).ShouldBe((1, 0));
        Build(session, "m").ShouldBe((1, 0));
        LipStatus.Of(session).Values.Sum(s => s.Missing + s.Gone.Count).ShouldBe(0);
    }

    [Fact]
    public void AFileEditedSinceIsLeftAsItIs()
    {
        _modlist.Voice("Talk", "nick", 1, 3, ".xwm");
        var session = Open("Talk");
        Build(session).ShouldBe((1, 0));
        File.WriteAllText(PathOf("nick/00000900_1.lip"), "mine");
        _modlist.Voice("Talk", "nick", 1, 4, ".xwm");

        Status(session).Edited.Count.ShouldBe(1);
        Build(session).ShouldBe((0, 0));
        File.ReadAllText(PathOf("nick/00000900_1.lip")).ShouldBe("mine");
    }

    [Fact]
    public void ALayersChoicesAreSavedAndReadBack()
    {
        foreach (var choices in new[] { LipChoices.None, Choices("Odd & <name>", "Data"), Choices("A") with { Own = true } })
        {
            var folder = _modlist.Tree.Path(Guid.NewGuid().ToString("N"));
            var project = new Project("P", null, [new RulesLayer("l", "Lips", EspWriter.Id) { Settings = choices }], [new LayerItem("l")]);
            ProjectFolder.Create(folder, project);

            var read = ProjectFolder.Load(folder).Unwrap().Project;

            read.SameAs(project).ShouldBeTrue();
            (read.Layers[0].Settings, read.Layers[0].Tool, read.Layers[0].Builds, read.Layers[0].TakesEdits).ShouldBe((choices, Contract.Projects.ToolKind.LipGenerator, true, false));
        }
        Choices("A", "b").ShouldBe(Choices("B", "a"));
        Choices("A").ShouldNotBe(Choices("B"));
    }

    private static LipChoices Choices(params string[] mods) => new() { Mods = mods.ToHashSet() };

    private static LipStatus Status(ProjectSession session) => LipStatus.Of(session)["l"];

    private static void Choose(ProjectSession session, params string[] mods) => session.Edit(p => LayerOperations.Choose(p, "l", Choices(mods)));

    private ProjectSession Open(params string[] mods) => new(
        GameData.Load(_modlist.Write().Open().Source), new Project("P", null, [new RulesLayer("l", "Lips", EspWriter.Id) { Settings = Choices(mods) }], [new LayerItem("l")]), _modlist.Tree.Path("project"), []);

    /// <returns>How many files got lip data, and how many gave none.</returns>
    private (int Made, int Nothing) Build(ProjectSession session, string layer = "l", Func<string, IWindowsHost>? host = null, ToolLog? log = null)
    {
        var outcome = new LipBuilder(session, new(_modlist.Program), _modlist.Tree.Path("cache"), host ?? (f => new ShellHost(f))).Build(layer, Mod, log: log, cancel: TestContext.Current.CancellationToken);
        outcome.Kept.ShouldBeEmpty();
        _failed = outcome.Failed;
        return (outcome.Made, outcome.Nothing.Count);
    }

    private string PathOf(string file) => Path.Combine(Mod, SpokenModlist.Folder, file);

    private LipLayout LayoutOf(string voice) => LipFile.LayoutOf(File.ReadAllBytes(PathOf($"{voice}/00000900_1.lip")));

    private List<string> Files() =>
        [.. Directory.EnumerateFiles(PathOf(""), "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(PathOf(""), f).Replace('\\', '/')).Order(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Runs only the first line's programs each time, and says nothing of the others.</summary>
    private sealed class HalfHost(string folder) : IWindowsHost
    {
        private readonly IWindowsHost _whole = new ShellHost(folder);

        private string? _first;

        public bool Installed => true;

        public string LocalAppData => _whole.LocalAppData;

        public string Documents => _whole.Documents;

        public string PathOf(string path) => _whole.PathOf(path);

        public void Prepare(ProgramWindows windows, HiddenDisplay? display = null, CancellationToken cancel = default) => _whole.Prepare(windows, display, cancel);

        public void TellGame(string game, string folder, CancellationToken cancel = default) => _whole.TellGame(game, folder, cancel);

        public ToolCommand Command(string program, IReadOnlyList<string> arguments, params IReadOnlyList<string> folders) => _whole.Command(program, arguments, folders);

        public void RunAll(IReadOnlyList<IReadOnlyList<WindowsRun>> queues, Action<WindowsRun, int> ended, CancellationToken cancel = default)
        {
            _first ??= queues[0][0].Folder;
            _whole.RunAll([.. queues.Select(q => q.Where(r => r.Folder == _first).ToList())], ended, cancel);
        }
    }
}
