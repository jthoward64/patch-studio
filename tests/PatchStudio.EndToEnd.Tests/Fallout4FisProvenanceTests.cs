// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>An item sorting run's FIS tags keep the Complex Sorter rule that gave each, and a tag picked by hand above the run's layer wins.</summary>
public sealed class Fallout4FisProvenanceTests
{
    private const string Fis2 = """
        [Plugin]
        id = fis2
        activeDefault = true
        useTagSet = FIS
        [Rules.NOTE]
        DNAM equals Voice|Sound = holotape_voice
        not SPECIAL:MasterESP equals Fallout4 = holotape_custom_mod
        [TagSet.FIS]
        holotape_voice = [HolotapeV]
        holotape_custom_mod = [Settings]
        """;

    private const string File = "Complex Sorter/Plugins/FIS2.ini";

    private static readonly RuleReason Because = new(new RuleSource(File, 7), "Complex Sorter rule holotape_custom_mod in [Rules.NOTE]");

    [Fact]
    public void ARunsTagKeepsTheRuleThatGaveItThroughItsLayerAndTheTraitsStateShowsIt()
    {
        using var setup = new Setup();
        var run = setup.Run(null);

        var state = run.Suggestions.ShouldHaveSingleItem();
        (state.Trait.QualifiedName, state.Reason, state.Rule).ShouldBe(("fis:Settings", Because.Reason, Because.Rule));
        setup.Generate(run);

        setup.Session.Project.Layers.Single(l => l.Id == "run").Rules.SelectMany(r => r.Changes).OfType<HasTrait>().ShouldHaveSingleItem()
            .ShouldBe(new HasTrait("fis:Settings", "fis:suggest", Because));
        setup.State("fis:Settings").AppliedBy.ShouldBe([new AppliedRule(Because, null)]);
        setup.Session.Replay.EditsOn[setup.Tape].Select(e => e.Origin.Own()).OfType<ProjectOrigin>()
            .Select(o => AppliedRule.Of(o.Rule, o.Trait!)).Distinct().ShouldBe([Because]);
    }

    [Fact]
    public void ATagPickedByHandAboveTheRunsLayerWinsOverTheRulesAndSurvivesRunningTheLayerAgain()
    {
        using var setup = new Setup();
        setup.Generate(setup.Run(null));
        setup.Session.AddLayer(_ => new RulesLayer("top", "Top", EspWriter.Id));
        setup.Session.Do([new ApplyTrait("fis:HolotapeT", [setup.Tape])]).Problems.ShouldBeEmpty();
        setup.Name().ShouldBe("[HolotapeT] Patrol Log");

        var again = setup.Run("run");
        again.Suggestions.ShouldHaveSingleItem().Trait.QualifiedName.ShouldBe("fis:Settings");
        setup.Session.Rerun("run", setup.Step(again)).Problems.ShouldBeEmpty();

        setup.Name().ShouldBe("[HolotapeT] Patrol Log");
        setup.Session.Replay.Traits[setup.Tape].Keys.ShouldBe(["fis:HolotapeT"]);
        setup.State("fis:HolotapeT").AppliedBy.ShouldBeEmpty();
        setup.State("fis:Settings").PresentOn.ShouldBeEmpty();
    }

    [Fact]
    public void WithTheHolotapeRuleOnARunTagsALogTapeLoreAndKeepsThatRuleAsWhatGaveIt()
    {
        using var setup = new Setup(log: true);
        var settings = new Dictionary<string, object> { ["lore-holotapes"] = true };
        var run = setup.Run(null, settings);

        var state = run.Suggestions.ShouldHaveSingleItem();
        (state.Trait.QualifiedName, state.Reason, state.Rule).ShouldBe(("fis:HolotapeT", "PatchStudio's holotape rule: no settings found", null));
        setup.Generate(run, settings);

        setup.Name().ShouldBe("[HolotapeT] Patrol Log");
        setup.Session.Project.Layers.Single(l => l.Id == "run").Rules.SelectMany(r => r.Changes).OfType<HasTrait>().ShouldHaveSingleItem()
            .ShouldBe(new HasTrait("fis:HolotapeT", "fis:suggest"));
        setup.Run("run").Suggestions.ShouldHaveSingleItem().Trait.QualifiedName.ShouldBe("fis:Settings");
    }

    // a mod's terminal holotape, which FIS2's rule for every mod's holotapes tags Settings
    // log: its terminal holds a log entry rather than nothing
    private sealed class Setup : IDisposable
    {
        private readonly TempTree _tree = new();

        public Setup(bool log = false)
        {
            var game = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
            var gear = new Fallout4Mod(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);
            var tape = gear.Holotapes.AddNew("Gear_PatrolLog");
            tape.Name = "Patrol Log";
            tape.Data = new HolotapeTerminal();
            if (log)
            {
                var terminal = gear.Terminals.AddNew("Gear_PatrolTerminal");
                terminal.BodyTexts = [new TerminalBodyText { Text = "Day one." }];
                tape.Data = new HolotapeTerminal { Terminal = terminal.ToNullableLink() };
            }
            Tape = tape.FormKey;
            _tree.Dir("game/Data/Complex Sorter/Plugins");
            game.WriteToBinary(_tree.Path("game/Data/Fallout4.esm"));
            gear.WriteToBinary(_tree.Path("game/Data/Gear.esp"));
            System.IO.File.WriteAllText(_tree.Path("game/Data/" + File), Fis2);
            _tree.Dir("game/Data/Interface/ItemSorter");
            System.IO.File.WriteAllText(
                _tree.Path("game/Data/Interface/ItemSorter/FIS (FallUI Item Sorter).xml"),
                """<TagConfiguration><tags iconLibraryFile="Lib.swf"><tag keyword="Settings" icon="I.Settings" /><tag keyword="HolotapeT" icon="I.HolotapeT" /><tag keyword="HolotapeV" icon="I.HolotapeV" /></tags></TagConfiguration>""");
            var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, _tree.Path("game"), _tree.File("plugins.txt", "*Gear.esp\n")));
            Session = new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), _tree.Path("project"), BuiltPatchers.All);
            Type = RecipeRunType.Of(Session.Patchers).Single(t => t.Id == RecipeType.ItemSorting);
        }

        public FormKey Tape { get; }

        public ProjectSession Session { get; }

        private RecipeRunType Type { get; }

        public RecipeRun Run(string? again, IReadOnlyDictionary<string, object>? settings = null) =>
            Session.RunRecipes(Session.Resolved([Tape]), new SuggestionAsk([.. Type.Recipes], Running: true, Settings: settings), null, again, TestContext.Current.CancellationToken);

        public GeneratedStep Step(RecipeRun run, IReadOnlyDictionary<string, object>? settings = null) => new(
            "Run", EspWriter.Id, new LayerRun(Type.Id, Type.Version, settings ?? new Dictionary<string, object>(), DateTimeOffset.UnixEpoch) { Inputs = run.Inputs },
            RecipeRuns.Actions([run]));

        public void Generate(RecipeRun run, IReadOnlyDictionary<string, object>? settings = null) => Session.Generate("run", Step(run, settings)).Problems.ShouldBeEmpty();

        public TraitState State(string trait) =>
            TraitStates.For(Session.Patchers, Session.Replay, Session.Resolved([Tape]), Session.Modlist, Session.Baseline, Session.Modlist.ModOf, TestContext.Current.CancellationToken)
                .Single(s => s.Trait.QualifiedName == trait);

        public string? Name() => TraitStates.Effective(Session.Replay, Session.Resolved([Tape]), Session.Modlist, Session.Baseline).Single().Name;

        public void Dispose() => _tree.Dispose();
    }
}
