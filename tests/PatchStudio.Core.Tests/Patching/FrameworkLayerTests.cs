// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class FrameworkLayerTests
{
    private const string Framework = "lines";

    [Fact]
    public async Task AFrameworkLayersEditIsAppliedByItsFrameworkReadingTheLayerAsWrittenAndIsTheLayersOwn()
    {
        using var game = new Game();
        var session = game.Open(Layered);
        var rule = new AddRule(new Edit(game.Hood, new AddKeyword(new KeywordForm(game.Keyword))));

        session.Do([rule]);
        await session.Settled();

        session.Replay.Edits.ShouldBeEmpty();
        var (layer, written) = session.Replay.Written.ShouldHaveSingleItem();
        layer.ShouldBe(new RuleLayer("f", Framework));
        var applied = session.Baseline(Game.Context(session, game.Hood)).ShouldHaveSingleItem();
        applied.Edit.ShouldBe(written.Edit);
        var origin = applied.Origin.ShouldBeOfType<LayerOrigin>();
        (origin.Layer!, origin.Project, origin.Runtime.Framework, origin.Runtime.Rule.Line).ShouldBe(("f", written.Origin, Framework, 1));
        origin.Own()!.ByHand.ShouldBeTrue();
        session.Baseline(Game.Context(session, game.Boots)).ShouldBeEmpty();
        session.Plan().Assignments.SelectMany(a => a.Edits).Select(e => e.Edit).ShouldBe([written.Edit]);
    }

    [Fact]
    public async Task AChangePublishesAtOnceWithItsFrameworkPendingAndTheRebuildPublishesOnceTheFrameworkReadsIt()
    {
        using var game = new Game();
        var session = game.Open(Layered);
        using var hold = new ManualResetEventSlim();
        session.Rebuilding = () => hold.Wait(TestContext.Current.CancellationToken);
        var rebuilt = 0;
        session.Rebuilt += (_, _) => Interlocked.Increment(ref rebuilt);

        session.Do([new AddRule(new Edit(game.Hood, new AddKeyword(new KeywordForm(game.Keyword))))]);
        var version = session.EditVersion;

        session.FrameworksPending.ShouldBeTrue();
        session.Replay.Written.ShouldHaveSingleItem();
        session.Baseline(Game.Context(session, game.Hood)).ShouldBeEmpty();
        hold.Set();
        await session.Settled();
        session.FrameworksPending.ShouldBeFalse();
        session.EditVersion.ShouldBe(version + 1);
        session.Baseline(Game.Context(session, game.Hood)).ShouldHaveSingleItem().Origin.ShouldBeOfType<LayerOrigin>();
        rebuilt.ShouldBe(1);
    }

    [Fact]
    public async Task ANewerChangeCancelsTheRebuildRunningSoTheFrameworksReadOnlyTheLatest()
    {
        using var game = new Game();
        var session = game.Open(Layered);
        using var hold = new ManualResetEventSlim();
        session.Rebuilding = () => hold.Wait(TestContext.Current.CancellationToken);
        var rebuilt = 0;
        session.Rebuilt += (_, _) => Interlocked.Increment(ref rebuilt);

        session.Do([new AddRule(new Edit(game.Hood, new AddKeyword(new KeywordForm(game.Keyword))))]);
        session.Undo();
        hold.Set();
        await session.Settled();

        session.FrameworksPending.ShouldBeFalse();
        session.Baseline(Game.Context(session, game.Hood)).ShouldBeEmpty();
        rebuilt.ShouldBe(0);

        session.Rebuilding = null;
        session.Do([new AddRule(new Edit(game.Hood, new AddKeyword(new KeywordForm(game.Keyword))))]);
        session.Do([new AddRule(new Edit(game.Boots, new AddKeyword(new KeywordForm(game.Keyword))))]);
        await session.Settled();

        session.Baseline(Game.Context(session, game.Hood)).ShouldHaveSingleItem();
        session.Baseline(Game.Context(session, game.Boots)).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task AFrameworkThatReadsNothingInGameHasItsLayersEditsAppliedAsTheProjectsOwn()
    {
        using var game = new Game();
        var project = new Project("P", null, [new RulesLayer("w", "Written", "writes")], [new LayerItem("w")]);
        var session = game.Open(project, new WriterOnly("writes"));

        session.Do([new AddRule(new Edit(game.Hood, new AddKeyword(new KeywordForm(game.Keyword))))]);
        await session.Settled();

        session.Replay.Written.ShouldBeEmpty();
        session.Replay.Edits.ShouldHaveSingleItem().Edit.Target.ShouldBe(game.Hood);
        session.FrameworksPending.ShouldBeFalse();
    }

    [Fact]
    public async Task APluginLayersFiltersDoNotSeeAFrameworkLayersEditsAsFrameworksApplyThemInGameAfterEveryPlugin()
    {
        using var game = new Game();
        var session = game.Open(Layered);
        session.Do([new AddRule(new Edit(game.Hood, new AddKeyword(new KeywordForm(game.Keyword))))]);
        session.Activate("p");

        session.Do([new AddRule(new Rule(new AllOf([new RecordTypeIs("Armor"), new HasKeyword(new KeywordForm(game.Keyword))]), [new SetName("Marked")]))]);
        await session.Settled();

        session.Replay.Edits.ShouldBeEmpty();
        session.Baseline(Game.Context(session, game.Hood)).ShouldHaveSingleItem().Origin.ShouldBeOfType<LayerOrigin>();
    }

    [Fact]
    public async Task TakingATraitOffInAFrameworkLayerTakesTheRecordOutOfTheLayersRuleWithoutWaitingOnTheFramework()
    {
        using var game = new Game();
        var session = game.Open(Layered);
        var tag = session.Patchers.Traits.ShouldHaveSingleItem().QualifiedName;
        session.Do([new ApplyTrait(tag, [game.Hood])]);
        await session.Settled();
        session.Baseline(Game.Context(session, game.Hood)).ShouldHaveSingleItem().Origin.Own()!.Trait.ShouldBe(tag);

        session.Do([new RemoveTrait(tag, [game.Hood])]);

        session.Active!.Rules.ShouldBeEmpty();
        await session.Settled();
        session.Baseline(Game.Context(session, game.Hood)).ShouldBeEmpty();
        session.Replay.Traits.ContainsKey(game.Hood).ShouldBeFalse();
    }

    [Fact]
    public void AChangeTheActiveLayersWriterCannotExpressIsRefusedLeavingTheProjectAsItWasAndNamesTheTargetsThatCan()
    {
        using var game = new Game();
        var session = game.Open(Layered);

        var refused = Should.Throw<InexpressibleStepException>(() => session.Do([new AddRule(new Edit(game.Hood, new SetName("Cowl")))]));

        (refused.Layer, refused.Creates).ShouldBe(("f", false));
        refused.Edits.ShouldBe([new Edit(game.Hood, new SetName("Cowl"))]);
        refused.Targets.ShouldContain(EspWriter.Id);
        refused.Targets.ShouldNotContain(Framework);
        session.Active!.Rules.ShouldBeEmpty();
        session.CanUndo.ShouldBeFalse();
        session.Do([new AddRule(new Edit(game.Hood, new AddKeyword(new KeywordForm(game.Keyword))))]);
        session.Active!.Rules.ShouldHaveSingleItem();
    }

    [Fact]
    public void ALayerOfAFrameworkTheGameAppliesLaterIsAboveOneOfAnEarlierFrameworkWhateverTheirStackOrder()
    {
        using var game = new Game();
        var tag = new AddKeyword(new KeywordForm(game.Keyword));
        var project = new Project(
            "P", null,
            [new RulesLayer("p", "Plugin", EspWriter.Id), new RulesLayer("fa", "A", "a"), new RulesLayer("fb", "B", "b", [Rule.For(new Edit(game.Boots, tag))], [])],
            [new LayerItem("p"), new LayerItem("fb"), new LayerItem("fa")]);
        var seen = new FakePatcher(
            "t", [new FakeTrait("holds", r => [new Edit(r.FormKey, new SetName("Holds"))]), new FakeTrait("lacks", r => [new Edit(r.FormKey, new SetName("Lacks"))])],
            [new FakeRecipe("seen", r => [r.Keywords.Contains(game.Keyword) ? "t:holds" : "t:lacks"])]);
        var session = game.Open(project, new LineFramework("a", game.Keyword), new LineFramework("b", game.Keyword), seen);
        string Suggested() => session.Suggest([Game.Context(session, game.Boots)], TestContext.Current.CancellationToken).ShouldHaveSingleItem().Trait.QualifiedName;

        session.Replay.Written.Select(w => w.Layer.Id).ShouldBe(["fb"]);
        Suggested().ShouldBe("t:lacks");
        session.Activate("fb");
        Suggested().ShouldBe("t:holds");
    }

    [Fact]
    public void AnEditNamingARecordTheProjectCreatesIsRefusedInAFrameworkLayerAndTheEditorSaysSoWhereTheExportLeavesItOut()
    {
        using var game = new Game();
        var made = new FormKey(ProjectRecords.Plugin, 0x800);
        var create = new CreateRecord("Keyword", made, "MadeKw");
        var tag = new Edit(game.Hood, new AddKeyword(new KeywordForm(made)));
        Project Holding(IReadOnlyList<Rule> rules) => Layered with
        {
            Layers = [new RulesLayer("p", "Plugin", EspWriter.Id, [], [create]), new RulesLayer("f", "Lines", Framework, rules, [])],
        };
        var session = game.Open(Holding([]));

        var refused = Should.Throw<InexpressibleStepException>(() => session.Do([new AddRule(tag)]));

        (refused.Layer, refused.Creates).ShouldBe(("f", false));
        refused.Edits.ShouldBe([tag]);
        refused.Targets.ShouldContain(EspWriter.Id);
        refused.Targets.ShouldNotContain(Framework);
        session.Active!.Rules.ShouldBeEmpty();

        var held = game.Open(Holding([Rule.For(tag)]));
        held.Plan().Unexpressed.Select(e => e.Edit).ShouldBe([tag]);
        held.LayerProblems.Select(p => p.Problem).OfType<LayerCannotExpress>().ShouldHaveSingleItem().Edits.ShouldBe([tag]);
    }

    [Fact]
    public async Task RetypingALayerKeepsWhatTheNewTargetExpressesAndMovesTheRestIntoALayerOfItsOldTargetAsOneUndoStep()
    {
        using var game = new Game();
        var session = game.Open(Layered);
        session.Activate("p");
        var keyword = new AddKeyword(new KeywordForm(game.Keyword));
        session.Do([new AddRule(new Edit(game.Boots, keyword))]);
        session.Do([new AddRule(new Rule(Rule.For(new Edit(game.Hood, keyword)).Filter, [keyword, new SetName("Cowl")]))]);

        session.Retype(["p"], Framework);
        await session.Settled();

        var retyped = session.Project.Layers.Single(l => l.Id == "p");
        retyped.Target.ShouldBe(Framework);
        retyped.Rules.Select(r => string.Join("|", r.Changes)).ShouldBe([keyword.ToString(), keyword.ToString()]);
        var rest = session.Project.Layers.Single(l => l.Id is not ("p" or "f"));
        rest.Target.ShouldBe(EspWriter.Id);
        rest.Rules.ShouldHaveSingleItem().Changes.ShouldBe([new SetName("Cowl")]);
        session.ActiveLayer.ShouldBe("p");
        session.Replay.Edits.Select(e => e.Edit).ShouldBe([new Edit(game.Hood, new SetName("Cowl"))]);
        session.Replay.Written.Select(w => w.Edit.Edit.Target).ShouldBe([game.Boots, game.Hood], ignoreOrder: true);

        session.Undo();

        session.Project.Layers.Select(l => (l.Id, l.Target)).ShouldBe([("p", EspWriter.Id), ("f", Framework)]);
        session.Project.Layers[0].Rules.Count.ShouldBe(2);
    }

    [Fact]
    public void WhatRetypingMovesOutOfALayerStaysInItsPlaceBehindItsMask()
    {
        using var game = new Game();
        var keyword = new AddKeyword(new KeywordForm(game.Keyword));
        var project = Layered with
        {
            Layers =
            [
                new RulesLayer("p", "Plugin", EspWriter.Id, [new Rule(new RecordTypeIs("Armor"), [keyword, new SetName("Same")])], []) { Mask = [new MaskEntry(game.Hood)] },
                new RulesLayer("q", "Above", EspWriter.Id, [Rule.For(new Edit(game.Boots, new SetName("Above")))], []),
                new RulesLayer("f", "Lines", Framework),
            ],
            Stack = [new FolderItem("x", "Folder", [new LayerItem("p")]), new LayerItem("q"), new LayerItem("f")],
        };
        var session = game.Open(project);
        session.Activate("q");

        session.Retype(["p"], Framework);

        var rest = session.Project.Layers.Single(l => l.Id is not ("p" or "q" or "f"));
        (rest.Target, rest.Mask.Single()).ShouldBe((EspWriter.Id, new MaskEntry(game.Hood)));
        session.Project.Stack.ShouldBe([new FolderItem("x", "Folder", [new LayerItem("p"), new LayerItem(rest.Id)]), new LayerItem("q"), new LayerItem("f")]);
        session.Replay.All.Select(e => e.Edit).ShouldBe(
            [new Edit(game.Boots, new SetName("Same")), new Edit(game.Boots, new SetName("Above")), new Edit(game.Boots, keyword)]);
    }

    [Fact]
    public void RetypingALayerSwitchedOffMovesOutWhatTheNewTargetCannotExpressIntoALayerAlsoSwitchedOff()
    {
        using var game = new Game();
        var keyword = new AddKeyword(new KeywordForm(game.Keyword));
        var project = Layered with
        {
            Layers = [new RulesLayer("p", "Plugin", EspWriter.Id, [new Rule(new FormIs(game.Hood), [keyword, new SetName("Cowl")])], []), new RulesLayer("f", "Lines", Framework)],
            Stack = [new LayerItem("p", Enabled: false), new LayerItem("f")],
        };
        var session = game.Open(project);

        session.RetypeMoves(["p"], Framework).ShouldBe((1, 0, EspWriter.Id));
        session.Retype(["p"], Framework);

        session.Project.Layers.Single(l => l.Id == "p").Rules.ShouldHaveSingleItem().Changes.ShouldBe([keyword]);
        var rest = session.Project.Layers.Single(l => l.Id is not ("p" or "f"));
        rest.Rules.ShouldHaveSingleItem().Changes.ShouldBe([new SetName("Cowl")]);
        session.Project.Stack.ShouldBe([new LayerItem("p", Enabled: false), new LayerItem(rest.Id, Enabled: false), new LayerItem("f")]);
        session.Replay.All.ShouldBeEmpty();
    }

    [Fact]
    public void AnEditTheActiveLayersWriterCannotExpressIsRefusedThoughAnotherLayerMakesTheSame()
    {
        using var game = new Game();
        var session = game.Open(Layered);
        var named = new Edit(game.Hood, new SetName("Cowl"));
        session.Activate("p");
        session.Do([new AddRule(named)]);
        session.Activate("f");

        Should.Throw<InexpressibleStepException>(() => session.Do([new AddRule(named)])).Edits.ShouldBe([named]);

        session.Active!.Rules.ShouldBeEmpty();
    }

    [Fact]
    public void ALayerHoldingWhatItsWriterCannotExpressIsFlaggedWithThoseEditsAsIsOneWhoseWriterIsNotInstalled()
    {
        using var game = new Game();
        var project = new Project(
            "P", null,
            [
                new RulesLayer("f", "Lines", Framework, [Rule.For(new Edit(game.Hood, new SetName("Cowl")))], []),
                new RulesLayer("g", "Gone", "gone", [Rule.For(new Edit(game.Boots, new SetName("Shoes")))], []),
            ],
            [new LayerItem("f"), new LayerItem("g")]);

        var session = game.Open(project);

        session.LayerProblems.Select(p => p.Problem).Cast<LayerCannotExpress>().Select(p => (p.Layer, p.Writer.Id, string.Join("|", p.Edits))).ShouldBe(
        [
            ("Lines", Framework, new Edit(game.Hood, new SetName("Cowl")).ToString()),
            ("Gone", "gone", new Edit(game.Boots, new SetName("Shoes")).ToString()),
        ]);
        session.Edit(p => p with { Layers = [p.Layers[0], p.Layers[1] with { Rules = [Rule.For(new Edit(game.Boots, new SetName("Boots")))] }] });
        session.Replay.Changed.ShouldBe([game.Boots]);
        session.LayerProblems.Select(p => p.Problem).Cast<LayerCannotExpress>().Select(p => (p.Layer, p.Writer.Id, string.Join("|", p.Edits))).ShouldBe(
        [
            ("Lines", Framework, new Edit(game.Hood, new SetName("Cowl")).ToString()),
            ("Gone", "gone", new Edit(game.Boots, new SetName("Boots")).ToString()),
        ]);
    }

    [Fact]
    public async Task AFrameworkLayerBelowAPluginLayerInTheStackStillSeesThePluginLayersEditsAsInGame()
    {
        using var game = new Game();
        var project = new Project("P", null, [new RulesLayer("p", "Plugin", EspWriter.Id), new RulesLayer("f", "Lines", Framework)], [new LayerItem("f"), new LayerItem("p")]);
        var session = game.Open(project);
        var keyword = new AddKeyword(new KeywordForm(game.Keyword));
        session.Do([new AddRule(new Edit(game.Hood, keyword))]);
        session.Activate("f");

        session.Do([new AddRule(new Rule(new AllOf([new RecordTypeIs("Armor"), new HasKeyword(new KeywordForm(game.Keyword))]), [keyword]))]);
        await session.Settled();

        session.Replay.Written.ShouldHaveSingleItem().Edit.Edit.Target.ShouldBe(game.Hood);
    }

    [Fact]
    public void AnInstalledCopyOfTheProjectsPluginIsLeftOutOfTheModlistAndPluginsLoadingAfterItAreWarnedOf()
    {
        using var tree = new TempTree();
        var project = Project.New("Armor Patch", null);
        var (hood, output) = Installed(tree, ProjectStamp.Description(project.Id));

        var session = ProjectSession.Open(TestAmethyst.Profile(tree, "+Base\n+Out\n+Later\n"), project, tree.Path("project"), []);

        session.Installed.ShouldBe(new InstalledOutput(["Out"], [output], [ModKey.FromFileName("Later.esp")]), new InstalledOutputComparer());
        Game.Context(session, hood).Name.ShouldBe("Hood");
        session.OutputProblems.ShouldHaveSingleItem().ShouldBeOfType<PluginsAfterProject>().After.ShouldBe([ModKey.FromFileName("Later.esp")]);
    }

    [Fact]
    public void OpeningWithTheProjectsPluginInstalledScansTheModlistOnceAndSeesItAsALoadWithoutThatModWould()
    {
        using var tree = new TempTree();
        var project = Project.New("Armor Patch", null);
        Installed(tree, ProjectStamp.Description(project.Id));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/mods/Out/textures/out.dds", "out");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/mods/Later/textures/later.dds", "later");
        var source = TestAmethyst.Profile(tree, "+Base\n+Out\n+Later\n");
        List<OpenStage> told = [];

        var data = ProjectSession.Open(source, project, tree.Path("project"), [], new Told(told)).Records.Data;

        told.Count(s => s is OpenStage.ScanningFiles or OpenStage.ReadingLoadOrder or OpenStage.IndexingArchives).ShouldBe(3);
        var without = GameData.Load(source.Excluding(["Out"]));
        data.Source.Layers.ShouldBe(without.Source.Layers);
        data.Loose.Files.Select(f => f.Path).ShouldBe(without.Loose.Files.Select(f => f.Path), ignoreOrder: true);
        data.LoadOrder.Plugins.Select(p => (p.ModKey, p.Active, p.Problem)).ShouldBe(without.LoadOrder.Plugins.Select(p => (p.ModKey, p.Active, p.Problem)));
        data.Archives.Archives.Select(a => a.FullPath).ShouldBe(without.Archives.Archives.Select(a => a.FullPath));
        data.LoosePath("textures/later.dds").ShouldNotBeNull();
        data.LoosePath("textures/out.dds").ShouldBeNull();
    }

    private sealed class Told(List<OpenStage> told) : IProgress<OpenStage>
    {
        public void Report(OpenStage value) => told.Add(value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("PatchStudio project 00000000-0000-0000-0000-000000000001")]
    public void APluginNamedLikeTheProjectsOutputWithoutItsStampIsAModOfTheModlist(string? description)
    {
        using var tree = new TempTree();
        var (hood, _) = Installed(tree, description);

        var session = ProjectSession.Open(TestAmethyst.Profile(tree, "+Base\n+Out\n+Later\n"), Project.New("Armor Patch", null), tree.Path("project"), []);

        session.Installed.ShouldBeNull();
        Game.Context(session, hood).Name.ShouldBe("Cowl");
        session.OutputProblems.ShouldBeEmpty();
    }

    [Fact]
    public void TheProjectsOwnExportInstalledInTheModlistIsKnownAsItsCopyWhenTheProjectOpensAgain()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        hood.Name = "Hood";
        tree.Dir($"{mods}/Base");
        tree.Dir($"{mods}/Out");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var first = ProjectSession.Open(TestAmethyst.Profile(tree, "+Base\n+Out\n"), Project.New("Armor Patch", null), tree.Path("project"), []);
        first.Do([new AddRule(new Edit(hood.FormKey, new SetName("Cowl")))]).Problems.ShouldBeEmpty();
        first.ExportAs(ExportFormat.Plugin, tree.Path($"{mods}/Out"), "Armor Patch").Problems.ShouldBeEmpty();
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Armor Patch.esp\n");

        var again = ProjectSession.Open(TestAmethyst.Profile(tree, "+Base\n+Out\n"), first.Project, tree.Path("project"), []);

        again.Installed.ShouldNotBeNull().Mods.ShouldBe(["Out"]);
        Game.Context(again, hood.FormKey).Name.ShouldBe("Hood");
    }

    // Base.esm's Hood, renamed Cowl by Armor Patch.esp in mod Out with the header description given, and Later.esp after it
    private static (FormKey Hood, ModKey Output) Installed(TempTree tree, string? description)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var hood = master.Armors.AddNew("Hood");
        hood.Name = "Hood";
        var output = new SkyrimMod(ModKey.FromFileName("Armor Patch.esp"), SkyrimRelease.SkyrimSE);
        output.ModHeader.Description = description;
        output.Armors.GetOrAddAsOverride(hood).Name = "Cowl";
        foreach (var (mod, plugin) in new[] { ("Base", master), ("Out", output), ("Later", new SkyrimMod(ModKey.FromFileName("Later.esp"), SkyrimRelease.SkyrimSE)) })
        {
            tree.Dir($"{mods}/{mod}");
            plugin.WriteToBinary(tree.Path($"{mods}/{mod}/{plugin.ModKey.FileName}"));
        }
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Armor Patch.esp\n*Later.esp\n");
        return (hood.FormKey, output.ModKey);
    }

    private sealed class InstalledOutputComparer : IEqualityComparer<InstalledOutput?>
    {
        public bool Equals(InstalledOutput? x, InstalledOutput? y) =>
            x is not null && y is not null && x.Mods.SequenceEqual(y.Mods) && x.Plugins.SequenceEqual(y.Plugins) && x.After.SequenceEqual(y.After);

        public int GetHashCode(InstalledOutput? obj) => obj?.Mods.Count ?? 0;
    }

    [Fact]
    public void TheStackIsInSectionsPluginFirstThenEachFrameworkEachWithOnlyItsLayersAndItsInstalledFilesAroundTheProjects()
    {
        using var game = new Game();
        var project = Layered with
        {
            Layers = [.. Layered.Layers, new RulesLayer("q", "Second", EspWriter.Id)],
            Stack = [new LayerItem("f"), new FolderItem("x", "Folder", [new LayerItem("p"), new LayerItem("q")])],
        };
        var session = game.Open(project);

        var sections = session.LayerSections(session.Project);

        sections.Select(s => (s.Target, s.Patcher)).ShouldBe([(EspWriter.Id, null), (Framework, Framework)]);
        sections[0].Items.ShouldBe([new FolderItem("x", "Folder", [new LayerItem("p"), new LayerItem("q")])]);
        sections[1].Items.ShouldBe([new LayerItem("f")]);
        static PatchStudio.Core.Import.RuleFile File(string path) => new("Lines", path, "Mod", [], null);
        var (below, above) = LayerSections.Around([File("Lines/A.txt"), File("Lines/Zed.txt")], ["Lines/Out_lines.txt"]);
        (below.Single().Path, above.Single().Path).ShouldBe(("Lines/A.txt", "Lines/Zed.txt"));
        LayerSections.Around([File("Lines/A.txt")], []).Below.ShouldHaveSingleItem();
    }

    [Fact]
    public void AFrameworkWhoseDllTheModlistHasHasASectionBeforeTheProjectHasALayerOfIt()
    {
        using var without = new Game();
        without.Open(Project.New("P", null)).LayerSections(Project.New("P", null)).Select(s => s.Target).ShouldBe([EspWriter.Id]);

        using var game = new Game();
        game.Install($"SKSE/Plugins/{Framework}");
        var sections = game.Open(Project.New("P", null)).LayerSections(Project.New("P", null));

        sections.Select(s => (s.Target, s.Patcher)).ShouldBe([(EspWriter.Id, null), (Framework, Framework)]);
        sections[1].Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task PluginsOnlyLeavesTheInstalledRuleFilesUnreadWhileTheProjectsFrameworkLayersStillApplyAndUndoReadsThemAgain()
    {
        using var game = new Game();
        game.Install("Lines/Installed_lines.txt", $"{game.Boots} {game.Keyword}\n");
        var session = game.Open(Layered);
        session.Baseline(Game.Context(session, game.Boots)).ShouldHaveSingleItem();
        session.Do([new AddRule(new Edit(game.Hood, new AddKeyword(new KeywordForm(game.Keyword))))]);
        await session.Settled();

        session.Edit(p => p with { PluginsOnly = true });
        await session.Settled();

        session.Baseline(Game.Context(session, game.Boots)).ShouldBeEmpty();
        session.InstalledRules().ShouldBeEmpty();
        session.RuleFiles().ShouldBeEmpty();
        session.Baseline(Game.Context(session, game.Hood)).ShouldHaveSingleItem().Origin.ShouldBeOfType<LayerOrigin>().Layer.ShouldBe("f");
        session.Undo();
        await session.Settled();
        session.Baseline(Game.Context(session, game.Boots)).ShouldHaveSingleItem();
        session.Baseline(Game.Context(session, game.Hood)).ShouldHaveSingleItem();

        using var reopened = new Game();
        reopened.Install("Lines/Installed_lines.txt", $"{reopened.Boots} {reopened.Keyword}\n");
        var plugins = reopened.Open(Layered with { PluginsOnly = true });
        plugins.Baseline(Game.Context(plugins, reopened.Boots)).ShouldBeEmpty();
        plugins.LayerSections(plugins.Project).Select(s => s.Target).ShouldBe([EspWriter.Id, Framework]);
    }

    [Fact]
    public void AGeneratedLayerReplaysItsContentTakesNoEditsOfferingALayerOfItsTargetAndRunningItAgainIsOneUndoStep()
    {
        using var game = new Game();
        var run = new LayerRun("x:tag", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch);
        Edit Tag(FormKey record) => new(record, new AddKeyword(new KeywordForm(game.Keyword)));
        var project = Layered with
        {
            Layers = [.. Layered.Layers, new RulesLayer("g", "Run", EspWriter.Id, [Rule.For(Tag(game.Hood))], []) { Run = run }],
            Stack = [new LayerItem("p"), new LayerItem("g"), new LayerItem("f")],
        };
        var session = game.Open(project);
        session.Activate("g");
        session.Replay.Edits.ShouldHaveSingleItem().Edit.ShouldBe(Tag(game.Hood));

        var refused = Should.Throw<InexpressibleStepException>(() => session.Do([new AddRule(Tag(game.Boots))]));

        (refused.Generated, refused.Layer, refused.Targets.Single()).ShouldBe((true, "g", EspWriter.Id));
        session.Project.SameAs(project).ShouldBeTrue();
        session.Edit(p => LayerOperations.Rerun(p, "g", [Rule.For(Tag(game.Boots))], [], run with { Version = "2" }));
        session.Replay.Edits.ShouldHaveSingleItem().Edit.ShouldBe(Tag(game.Boots));
        session.Undo();
        session.Replay.Edits.ShouldHaveSingleItem().Edit.ShouldBe(Tag(game.Hood));
        session.Project.Layers.Single(l => l.Id == "g").Run.ShouldBe(run);
    }

    [Fact]
    public void AMaskLeavesARecordOrOnePartOutOfItsLayerReplayingOnlyThoseRecordsAndOutlivesARerun()
    {
        using var game = new Game();
        var tag = new AddKeyword(new KeywordForm(game.Keyword));
        var rule = new Rule(new AnyOf([new FormIs(game.Hood), new FormIs(game.Boots)]), [tag, new SetName("Tagged")]);
        var run = new LayerRun("x", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch);
        var project = Layered with
        {
            Layers = [.. Layered.Layers, new RulesLayer("g", "Run", EspWriter.Id, [rule], []) { Run = run }],
            Stack = [new LayerItem("p"), new LayerItem("g"), new LayerItem("f")],
        };
        var session = game.Open(project);
        Change[] On(FormKey record) => [.. session.Replay.AllOn[record].Select(e => e.Edit.Change)];
        On(game.Boots).ShouldBe([tag, new SetName("Tagged")]);

        var replay = session.Do([new MaskEdits("g", [new MaskEntry(game.Boots), new MaskEntry(game.Hood, new AddKeyword(new KeywordForm(FormKey.Factory("000123:Other.esp"))))])]);

        replay.Changed.ShouldNotBeNull().ShouldBe([game.Boots, game.Hood], ignoreOrder: true);
        On(game.Boots).ShouldBeEmpty();
        On(game.Hood).ShouldBe([tag, new SetName("Tagged")]);
        session.Do([new MaskEdits("g", [new MaskEntry(game.Hood, new AddKeyword(new KeywordForm(game.Keyword)))])]);
        On(game.Hood).ShouldBe([new SetName("Tagged")]);
        session.UnusedMask("g").ShouldBe([new MaskEntry(game.Hood, new AddKeyword(new KeywordForm(FormKey.Factory("000123:Other.esp"))))]);
        session.Edit(p => LayerOperations.Rerun(p, "g", [rule with { Changes = [tag, new SetName("Again")] }], [], run with { Version = "2" }));
        On(game.Hood).ShouldBe([new SetName("Again")]);
        On(game.Boots).ShouldBeEmpty();
        session.Undo();
        session.Undo();
        On(game.Hood).ShouldBe([tag, new SetName("Tagged")]);
        session.Project.Layers.Single(l => l.Id == "g").Mask.Select(m => m.Record).ShouldBe([game.Boots, game.Hood]);

        using var tree = new TempTree();
        ProjectFolder.Create(tree.Path("P"), session.Project);
        ProjectFolder.Load(tree.Path("P")).Unwrap().Project.Layers.Single(l => l.Id == "g").Mask.ShouldBe(session.Project.Layers.Single(l => l.Id == "g").Mask);
    }

    [Fact]
    public void ARuleTwoLayersHoldIsEachLayersOwnInBoth()
    {
        using var game = new Game();
        var rule = Rule.For(new Edit(game.Hood, new SetName("Hood")));
        var project = Layered with
        {
            Layers = [new RulesLayer("p", "Plugin", EspWriter.Id, [rule], []) { Mask = [new MaskEntry(game.Hood)] }, new RulesLayer("g", "Other", EspWriter.Id, [rule], [])],
            Stack = [new LayerItem("p"), new LayerItem("g")],
        };
        var session = game.Open(project);

        session.ContentOf("g").Edits.ShouldBe(1);
        session.ContentOf("p").Edits.ShouldBe(0);
        session.Replay.Edits.Select(e => e.Origin.Own()!.Layer).ShouldBe(["g"]);
    }

    [Fact]
    public void AGeneratedLayerKeepsItsTypeWhenTheNewOneCannotHoldAllOfIt()
    {
        using var game = new Game();
        var run = new LayerRun("x", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch);
        var project = Layered with
        {
            Layers = [.. Layered.Layers, new RulesLayer("g", "Run", EspWriter.Id, [Rule.For(new Edit(game.Hood, new SetName("Hood"))), Rule.For(new Edit(game.Hood, new AddKeyword(new KeywordForm(game.Keyword))))], []) { Run = run }],
            Stack = [new LayerItem("p"), new LayerItem("g"), new LayerItem("f")],
        };
        var session = game.Open(project);

        var refused = Should.Throw<PatchStudio.Core.ProblemException>(() => session.Retype(["g"], Framework)).Problem.ShouldBeOfType<GeneratedKeepsType>();

        refused.Layer.ShouldBe("Run");
        session.Project.SameAs(project).ShouldBeTrue();
        var keywords = project with { Layers = [.. project.Layers.Select(l => l.Id == "g" ? l with { Rules = [l.Rules[1]] } : l)] };
        var only = game.Open(keywords);
        only.Retype(["g"], Framework);
        only.Project.Layers.Single(l => l.Id == "g").Target.ShouldBe(Framework);
    }

    [Fact]
    public async Task ALayerItsFrameworkReadsBackOtherwiseThanItsEditsMeanCountsTheRecordsOnceTheFrameworkReadIt()
    {
        using var game = new Game();
        var session = game.Open(Layered, new LineFramework(Framework, game.Keyword, leftOut: game.Boots));
        var tag = new AddKeyword(new KeywordForm(game.Keyword));

        session.Do([new AddRule(new Edit(game.Hood, tag)), new AddRule(new Edit(game.Boots, tag))]);
        await session.Settled();

        session.Unused(["p", "f"], CancellationToken.None).ShouldBe([("p", 0, 0, 0), ("f", 0, 0, 1)]);
        var written = game.Open(Layered);
        written.Do([new AddRule(new Edit(game.Hood, tag)), new AddRule(new Edit(game.Boots, tag))]);
        await written.Settled();
        written.Unused(["f"], CancellationToken.None).ShouldBe([("f", 0, 0, 0)]);
    }

    [Fact]
    public async Task ASnapshotKeepsReadingTheStateItWasTakenFromOnceAChangeAndTheFrameworksRebuildPublish()
    {
        using var game = new Game();
        var session = game.Open(Layered);
        var hood = session.Resolved([game.Hood])[0];
        var now = session.Now;

        session.Do([new AddRule(new Edit(game.Hood, new AddKeyword(new KeywordForm(game.Keyword))))]);
        await session.Settled();

        session.Baseline(hood).ShouldHaveSingleItem();
        now.Baseline(hood).ShouldBeEmpty();
        now.Hand.On(game.Hood).ShouldBeEmpty();
        now.Writers.Select(w => w.Info.Id).ShouldBe(session.Writers.Select(w => w.Info.Id));
    }

    [Fact]
    public async Task TheFrameworksReadOnlyTheFilesAWriterSaysItWrote()
    {
        using var game = new Game();
        var session = game.Open(Layered, new LineFramework(Framework, game.Keyword, stray: game.Boots));

        session.Do([new AddRule(new Edit(game.Hood, new AddKeyword(new KeywordForm(game.Keyword))))]);
        await session.Settled();

        session.Baseline(session.Resolved([game.Hood])[0]).ShouldHaveSingleItem();
        session.Baseline(session.Resolved([game.Boots])[0]).ShouldBeEmpty();
        var differ = session.LayerProblems.Select(p => p.Problem).OfType<WrittenFilesDiffer>().ShouldHaveSingleItem();
        (differ.Layer, differ.Files.Single()).ShouldBe(("Lines", "Lines/stray_lines.txt"));
    }

    [Fact]
    public async Task AFileAWriterSaysItWroteButDidNotIsAProblemOnTheLayer()
    {
        using var game = new Game();
        var session = game.Open(Layered, new LineFramework(Framework, game.Keyword, phantom: true));

        session.Do([new AddRule(new Edit(game.Hood, new AddKeyword(new KeywordForm(game.Keyword))))]);
        await session.Settled();

        session.Baseline(session.Resolved([game.Hood])[0]).ShouldHaveSingleItem();
        session.LayerProblems.Select(p => p.Problem).OfType<WrittenFilesDiffer>().ShouldHaveSingleItem().Files.ShouldBe(["Lines/phantom.txt"]);
    }

    [Fact]
    public async Task AWriterThatFailsPartwayIsTheLayersOneProblemRatherThanTheFilesItLeftBehind()
    {
        using var game = new Game();
        var session = game.Open(Layered, new LineFramework(Framework, game.Keyword, fails: true));

        session.Do([new AddRule(new Edit(game.Hood, new AddKeyword(new KeywordForm(game.Keyword))))]);
        await session.Settled();

        session.Baseline(session.Resolved([game.Hood])[0]).ShouldBeEmpty();
        var failed = session.LayerProblems.ShouldHaveSingleItem().Problem.ShouldBeOfType<WriterFailed>();
        failed.Writer.Id.ShouldBe(Framework);
    }

    [Fact]
    public async Task TwoFrameworksWritingOneFileIsAProblemOnTheirLayersUntilAChangeEndsItAndTheFrameworksStayAsLastRead()
    {
        using var game = new Game();
        var tag = new AddKeyword(new KeywordForm(game.Keyword));
        // both write Lines/P_x_a.txt
        var project = new Project("P", null, [new RulesLayer("1", "One", "a"), new RulesLayer("2", "Two", "x_a")], [new LayerItem("1"), new LayerItem("2")])
        {
            OutputNames = new Dictionary<string, string> { ["a"] = "P_x" },
        };
        var session = game.Open(project, new LineFramework("a", game.Keyword), new LineFramework("x_a", game.Keyword));
        session.Activate("1");
        session.Do([new AddRule(new Edit(game.Hood, tag))]);
        await session.Settled();
        session.LayerProblems.ShouldBeEmpty();
        session.Activate("2");

        session.Do([new AddRule(new Edit(game.Boots, tag))]);
        await session.Settled();

        session.FrameworksPending.ShouldBeFalse();
        session.LayerProblems.Select(p => (p.Layer, p.Problem.ShouldBeOfType<WriterFailed>().Writer.Id)).ShouldBe([("1", "a"), ("2", "x_a")], ignoreOrder: true);
        session.Baseline(Game.Context(session, game.Hood)).ShouldHaveSingleItem().Origin.ShouldBeOfType<LayerOrigin>();

        session.Undo();
        await session.Settled();

        session.FrameworksPending.ShouldBeFalse();
        session.LayerProblems.ShouldBeEmpty();
        session.Baseline(Game.Context(session, game.Hood)).ShouldHaveSingleItem().Origin.ShouldBeOfType<LayerOrigin>();
    }

    [Fact]
    public async Task ARecordReadBackOtherwiseIsCountedAgainOnceAChangeReachesIt()
    {
        using var game = new Game();
        var session = game.Open(Layered, new LineFramework(Framework, game.Keyword, leftOut: game.Boots));
        var tag = new AddRule(new Edit(game.Boots, new AddKeyword(new KeywordForm(game.Keyword))));
        session.Do([new AddRule(new Edit(game.Hood, new AddKeyword(new KeywordForm(game.Keyword)))), tag]);
        await session.Settled();
        session.Unused(["f"], CancellationToken.None).ShouldBe([("f", 0, 0, 1)]);

        session.Do([new RemoveRule(tag.Rule)]);
        await session.Settled();
        session.Unused(["f"], CancellationToken.None).ShouldBe([("f", 0, 0, 0)]);
        session.Do([tag]);
        await session.Settled();
        session.Unused(["f"], CancellationToken.None).ShouldBe([("f", 0, 0, 1)]);
    }

    [Fact]
    public async Task ALayerWhoseFrameworkGivesNothingIsNotReadOtherwiseWhereALaterFrameworkTakesTheSameKeywordOff()
    {
        using var game = new Game();
        var session = game.Open(Layered, new LineFramework(Framework, game.Keyword, skipsHeld: true), new Remover(game.Keyword));
        var tag = new AddKeyword(new KeywordForm(game.Keyword));

        session.Do([new AddRule(new Edit(game.Hood, tag))]);
        session.Activate("p");
        session.Do([new AddRule(new Edit(game.Hood, tag))]);
        await session.Settled();

        session.Baseline(session.Resolved([game.Hood])[0]).Select(e => e.Edit.Change).ShouldBe([new RemoveKeyword(new KeywordForm(game.Keyword))]);
        session.Unused(["p", "f"], CancellationToken.None).ShouldBe([("p", 0, 0, 0), ("f", 0, 0, 0)]);
    }

    [Fact]
    public async Task ALayerWhoseFrameworkSkipsWhatTheRecordAlreadyHoldsIsNotCountedAsReadOtherwise()
    {
        using var game = new Game();
        var session = game.Open(Layered, new LineFramework(Framework, game.Keyword, skipsHeld: true));
        var tag = new AddKeyword(new KeywordForm(game.Keyword));

        session.Do([new AddRule(new Edit(game.Hood, tag)), new AddRule(new Edit(game.Boots, tag))]);
        session.Activate("p");
        session.Do([new AddRule(new Edit(game.Hood, tag))]);
        await session.Settled();

        session.Baseline(session.Resolved([game.Hood])[0]).ShouldBeEmpty();
        session.Unused(["p", "f"], CancellationToken.None).ShouldBe([("p", 0, 0, 0), ("f", 0, 0, 0)]);
    }

    [Fact]
    public void AnEditALaterLayerDecidesAgainIsOverriddenAndEachLayerShowsInTheRecordsLayersByName()
    {
        using var game = new Game();
        var tag = new AddKeyword(new KeywordForm(game.Keyword));
        var project = new Project(
            "P", null,
            [
                new RulesLayer("a", "Low", EspWriter.Id, [new Rule(new FormIs(game.Hood), [new SetName("Low"), tag]), new Rule(new FormIs(game.Boots), [new SetName("Boots")])], []),
                new RulesLayer("b", "High", EspWriter.Id, [new Rule(new FormIs(game.Hood), [new SetName("High")]), new Rule(new FormIs(game.Boots), [new AddNameTag(NameTagPosition.Suffix, "[X]")])], []),
            ],
            [new LayerItem("a"), new LayerItem("b")]);
        var session = game.Open(project);

        session.OverriddenEdits("a").Select(e => e.Edit).ShouldBe([new Edit(game.Hood, new SetName("Low"))]);
        session.OverriddenEdits("b").ShouldBeEmpty();
        session.Unused(["a", "b"], CancellationToken.None).ShouldBe([("a", 1, 0, 0), ("b", 0, 0, 0)]);
        session.Records.Read([(session.Records.Kind("Armor"), session.Records.Catalog(session.Records.Kind("Armor")).Records)]);
        session.Layers(game.Hood, "Edits").Layers.Select(l => l.Name).ShouldBe(["Low", "High"]);
        session.Layers(game.Hood, "Edits").Layers[0].Record.ShouldBeAssignableTo<IArmorGetter>()!.Name!.String.ShouldBe("Low");
    }

    [Fact]
    public void AnEditAFrameworkLayerDecidesAgainIsOverriddenInTheFrameworkLayerBelowAndInAPluginLayerGivingAnotherValue()
    {
        using var game = new Game();
        static Rule Named(FormKey record, string name) => Rule.For(new Edit(record, new SetName(name)));
        var project = new Project(
            "P", null,
            [
                new RulesLayer("p", "Plugin", EspWriter.Id, [Named(game.Hood, "Plugin"), Named(game.Boots, "High")], []),
                new RulesLayer("low", "Low", Framework, [Named(game.Hood, "Low")], []),
                new RulesLayer("high", "High", Framework, [Named(game.Hood, "High"), Named(game.Boots, "High")], []),
            ],
            [new LayerItem("p"), new LayerItem("low"), new LayerItem("high")]);
        var session = game.Open(project);

        session.OverriddenEdits("low").Select(e => e.Edit).ShouldBe([new Edit(game.Hood, new SetName("Low"))]);
        session.OverriddenEdits("p").Select(e => e.Edit).ShouldBe([new Edit(game.Hood, new SetName("Plugin"))]);
        session.OverriddenEdits("high").ShouldBeEmpty();
    }

    private static Project Layered => new(
        "P", null, [new RulesLayer("p", "Plugin", EspWriter.Id), new RulesLayer("f", "Lines", Framework)], [new LayerItem("p"), new LayerItem("f")]);

    private sealed class Game : IDisposable
    {
        private readonly TempTree _tree = new();
        private readonly SkyrimMod _master = new(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);

        public Game()
        {
            Keyword = _master.Keywords.AddNew("Kw").FormKey;
            Hood = _master.Armors.AddNew("Hood").FormKey;
            Boots = _master.Armors.AddNew("Boots").FormKey;
        }

        public FormKey Keyword { get; }

        public FormKey Hood { get; }

        public FormKey Boots { get; }

        /// <summary>Puts a file at the data path in the mod Base.</summary>
        public void Install(string dataPath, string content = "") => _tree.File($"{TestAmethyst.Skyrim}/profiles/P/mods/Base/{dataPath}", content);

        public ProjectSession Open(Project project, params IPatcher[] patchers)
        {
            var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
            _tree.Dir($"{mods}/Base");
            _master.WriteToBinary(_tree.Path($"{mods}/Base/Base.esm"));
            _tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
            return new ProjectSession(GameData.Load(TestAmethyst.Profile(_tree, "+Base\n")), project, _tree.Path("project"), patchers.Length > 0 ? patchers : [new LineFramework(Framework, Keyword)]);
        }

        public static IRecordContext Context(ProjectSession session, FormKey record)
        {
            var armor = session.Records.Kind("Armor");
            return session.Contexts(armor, session.Records.Catalog(armor).Records.Where(r => r.FormKey == record)).Single();
        }

        public void Dispose() => _tree.Dispose();
    }

    // a runtime framework applying after the Lines one that takes the keyword off every record holding it
    private sealed class Remover(FormKey keyword) : IPatcher, IPatcherSession, IRuntimeLayer
    {
        public PatcherManifest Manifest { get; } = new("remover", "Remover", new Version(1, 0), HostContract.Version);

        public RuntimeLayerInfo Info { get; } = new("Remover", new HashSet<Type> { typeof(RemoveKeyword) }, new RuntimeStage(ExtenderMessage.SkseActorLoad, "Remover.dll"));

        public IReadOnlyList<ITrait> Traits => [];

        public bool HasRuntimeLayers => true;

        public IReadOnlyList<IRuntimeLayer> RuntimeLayers => [this];

        public IReadOnlyList<UnreadLines> Problems => [];

        public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) => PatcherOpening.Opened(this);

        public IEnumerable<RuntimeEdit> Expand(IRecordContext record) =>
            record.Keywords.Contains(keyword) ? [new RuntimeEdit(new Edit(record.FormKey, new RemoveKeyword(new KeywordForm(keyword))), new RuleSource("Remover.dll", 1))] : [];
    }

    // writes each keyword it is given as a line of a file under Lines/, but none for the record it leaves out, and in game gives each record the
    // keywords those files name, if skipping held ones only those it lacks, one session per opening; a stray record gets a line in a file it does not
    // say it wrote, a phantom file is said to be written but is not, and a failing one throws once its file is written
    private sealed class LineFramework(string id, FormKey keyword, FormKey? leftOut = null, bool skipsHeld = false, FormKey? stray = null, bool phantom = false, bool fails = false) : IPatcher
    {
        public PatcherManifest Manifest { get; } = new(id, id, new Version(1, 0), HostContract.Version);

        public RuleFilePlaces? RuleFilePlaces { get; } = new(["Lines"], []);

        public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) => PatcherOpening.Opened(new Session(id, modlist, keyword, leftOut, skipsHeld, stray, phantom, fails));

        private sealed class Session(string id, IModlistContext modlist, FormKey keyword, FormKey? leftOut, bool skipsHeld, FormKey? stray, bool phantom, bool fails) : IPatcherSession, IWriter
        {
            public WriterInfo Info { get; } = new(id, id);

            public IReadOnlyList<IWriter> Writers => [this];

            public IReadOnlyList<ITrait> Traits { get; } = [new Tag(keyword)];

            public IReadOnlyList<IRuntimeLayer> RuntimeLayers => field ??= [new Layer(id, Read(), skipsHeld)];

            public bool CanExpress(Edit edit, IRecordContext target) => edit.Change is AddKeyword { Keyword: KeywordForm };

            public WriteResult Write(WriteRequest request)
            {
                var path = $"Lines/{request.Name}_{id}.txt";
                request.Output.WriteLines(path, request.Edits.Where(e => e.Target != leftOut).Select(e => $"{e.Target} {((KeywordForm)((AddKeyword)e.Change).Keyword).FormKey}"));
                if (stray is { } unsaid)
                {
                    request.Output.WriteLines($"Lines/stray_{id}.txt", [$"{unsaid} {keyword}"]);
                }
                return fails ? throw new IOException("disk full") : new(phantom ? [path, "Lines/phantom.txt"] : [path], []);
            }

            private List<(FormKey Record, FormKey Keyword, RuleSource Source)> Read() =>
            [
                .. modlist.FilesUnder("Lines").Where(p => p.EndsWith($"_{id}.txt", StringComparison.OrdinalIgnoreCase)).Order(StringComparer.OrdinalIgnoreCase)
                    .SelectMany(path =>
                    {
                        using var reader = new StreamReader(modlist.OpenFile(path)!);
                        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries)
                            .Select((line, i) => line.Split(' ') is [var record, var given]
                                ? (FormKey.Factory(record), FormKey.Factory(given), new RuleSource(path, i + 1))
                                : throw new FormatException(line))
                            .ToList();
                    }),
            ];
        }

        private sealed class Layer(string id, List<(FormKey Record, FormKey Keyword, RuleSource Source)> lines, bool skipsHeld) : IRuntimeLayer
        {
            public RuntimeLayerInfo Info { get; } = new(id, new HashSet<Type> { typeof(AddKeyword) }, new RuntimeStage(ExtenderMessage.SkseDataLoaded, id, null));

            public IReadOnlyList<UnreadLines> Problems => [];

            public IEnumerable<RuntimeEdit> Expand(IRecordContext record) =>
                lines.Where(l => l.Record == record.FormKey && !(skipsHeld && record.Keywords.Contains(l.Keyword))).Select(l => new RuntimeEdit(new Edit(record.FormKey, new AddKeyword(new KeywordForm(l.Keyword))), l.Source));
        }

        private sealed class Tag(FormKey keyword) : ITrait
        {
            public TraitInfo Info { get; } = new("tag", "Tag");

            public bool AppliesTo(IRecordContext record) => true;

            public IEnumerable<Edit> Expand(IRecordContext record) => [new Edit(record.FormKey, new AddKeyword(new KeywordForm(keyword)))];
        }
    }

    // a writer whose patcher has no runtime layer
    private sealed class WriterOnly(string id) : IPatcher, IPatcherSession, IWriter
    {
        public PatcherManifest Manifest { get; } = new(id, id, new Version(1, 0), HostContract.Version);

        public WriterInfo Info { get; } = new(id, id);

        public IReadOnlyList<IWriter> Writers => [this];

        public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) => PatcherOpening.Opened(this);

        public bool CanExpress(Edit edit, IRecordContext target) => true;

        public WriteResult Write(WriteRequest request) => new([], []);
    }
}
