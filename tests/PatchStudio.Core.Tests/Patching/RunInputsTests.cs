// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class RunInputsTests
{
    [Fact]
    public void ARunKeepsTheTypesItReadFingerprintsOfTheWholeAndItsFilesAndEachRecordAskedAndItsLayerKeepsThemThroughTheFolder()
    {
        using var setup = new Setup();
        setup.Reading.Crafting = true;
        var inputs = setup.Run(null, setup.Cuirass, setup.Helmet).Inputs;

        inputs.Below.ShouldNotBeNull().Types.ShouldBe(["Armor", "ConstructibleObject"], ignoreOrder: true);
        (inputs.Below.Plugins, inputs.Below.Frameworks, inputs.Below.Layers).ShouldSatisfyAllConditions(
            p => p.Plugins.ShouldNotBeEmpty(), p => p.Frameworks.ShouldNotBeEmpty(), p => p.Layers.ShouldNotBeEmpty());
        inputs.Asked.ShouldBe([setup.Cuirass, setup.Helmet], ignoreOrder: true);
        inputs.Files["meshes/armory/cuirass.nif"].ShouldStartWith("Meshes|3|");
        inputs.Files["meshes/armory/helmet.nif"].ShouldBeEmpty();
        inputs.Listings.Keys.ShouldBe(["textures/armory"]);

        using var tree = new TempTree();
        var layer = new RulesLayer("r", "Run", EspWriter.Id, [], []) { Run = new LayerRun("t", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch) { Inputs = inputs } };
        ProjectFolder.Save(tree.Path("P"), new Project("P", null, [layer], [new LayerItem("r")], "r"));
        var content = Directory.GetFiles(tree.Path("P/runs"), "*.xml").Single();
        XDocument.Load(content).Root!.Elements().Single(e => e.Name.LocalName == "inputs").Attribute("types")!.Value.ShouldBe("Armor,ConstructibleObject");
        ProjectFolder.Load(tree.Path("P")).Unwrap().Project.Layers.Single().Run!.Inputs.SameAs(inputs).ShouldBeTrue();
    }

    [Fact]
    public void AnEditBelowOnARecordAskedAboutStalesTheLayerAndRunningItAgainReplacesItsWholeContentAsOneUndoStep()
    {
        using var setup = new Setup();
        setup.Generate("run", setup.Run(null, setup.Cuirass, setup.Helmet), [new AddRule(new Edit(setup.Cuirass, new SetName("Tagged"))), new AddRule(new Edit(setup.Helmet, new SetName("Kept")))]);
        setup.Session.StalenessOf("run").Stale.ShouldBeFalse();
        var before = setup.Session.Project.Layers.Single(l => l.Id == "run");

        setup.Session.Edit(p => LayerOperations.Activate(p, Project.FirstLayer));
        setup.Session.Do([new AddRule(new Edit(setup.Cuirass, new SetField(RecordField.Weight, 3)))]);

        setup.Session.StalenessOf("run").Reasons.ShouldBe([StaleReason.Records]);
        var again = setup.Run("run", setup.Cuirass, setup.Helmet);
        var rerun = before.Run! with { Inputs = again.Inputs, Ran = DateTimeOffset.UnixEpoch.AddDays(1) };
        setup.Session.Rerun("run", new GeneratedStep("Run", EspWriter.Id, rerun, [new AddRule(new Edit(setup.Cuirass, new SetName("Again")))]));

        setup.Session.StalenessOf("run").Stale.ShouldBeFalse();
        var layer = setup.Session.Project.Layers.Single(l => l.Id == "run");
        (layer.Run, layer.Rules.Count).ShouldBe((rerun, 1));
        layer.Run!.Inputs.Asked.ShouldBe([setup.Cuirass, setup.Helmet], ignoreOrder: true);
        setup.Session.Replay.AllOn[setup.Cuirass].Select(e => e.Edit.Change).OfType<SetName>().ShouldBe([new SetName("Again")]);
        setup.Session.Replay.AllOn[setup.Helmet].Select(e => e.Edit.Change).OfType<SetName>().ShouldBeEmpty();
        setup.Session.Undo();
        var undone = setup.Session.Project.Layers.Single(l => l.Id == "run");
        undone.Run.ShouldBeSameAs(before.Run);
        undone.Rules.ShouldBe(before.Rules);
        setup.Session.Replay.AllOn[setup.Cuirass].Select(e => e.Edit.Change).OfType<SetName>().ShouldBe([new SetName("Tagged")]);
        setup.Session.Replay.AllOn[setup.Helmet].Select(e => e.Edit.Change).OfType<SetName>().ShouldBe([new SetName("Kept")]);
    }

    [Fact]
    public void RunningALayerAgainReplaysOnlyTheRecordsWhoseRulesChanged()
    {
        using var setup = new Setup();
        IReadOnlyList<ProjectAction> Gave(string cuirass) => [new AddRule(new Edit(setup.Cuirass, new SetName(cuirass))), new AddRule(new Edit(setup.Helmet, new SetName("Kept")))];
        setup.Generate("run", setup.Run(null, setup.Cuirass, setup.Helmet), Gave("Tagged"));
        var run = setup.Session.Project.Layers.Single(l => l.Id == "run").Run!;

        setup.Session.Rerun("run", new GeneratedStep("Run", EspWriter.Id, run, Gave("Tagged"))).Changed.ShouldBeEmpty();
        setup.Session.Rerun("run", new GeneratedStep("Run", EspWriter.Id, run, Gave("Again"))).Changed.ShouldBe([setup.Cuirass]);

        setup.Session.Replay.AllOn[setup.Cuirass].Select(e => e.Edit.Change).ShouldBe([new SetName("Again")]);
        setup.Session.Replay.AllOn[setup.Helmet].Select(e => e.Edit.Change).ShouldBe([new SetName("Kept")]);
        setup.Session.Undo().Changed.ShouldBe([setup.Cuirass]);
        setup.Session.Replay.AllOn[setup.Cuirass].Select(e => e.Edit.Change).ShouldBe([new SetName("Tagged")]);
    }

    [Fact]
    public void ARunAgainItsLayersWriterCannotExpressIsRefusedNamingWhatItCannotAndLeavesTheLayerAsItWas()
    {
        using var setup = new Setup();
        var run = new LayerRun(RecipeRunType.SuggestionsId, "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch) { Inputs = setup.Run(null, setup.Cuirass).Inputs };
        setup.Session.Generate("run", new GeneratedStep("Run", "gone", run, []));
        var before = setup.Session.Project;

        var refused = Should.Throw<ProblemException>(() => setup.Session.Rerun("run", new GeneratedStep("Run", "gone", run, [new AddRule(new Edit(setup.Cuirass, new SetName("Again")))])));

        var problem = refused.Problem.ShouldBeOfType<LayerCannotExpress>();
        (problem.Layer, problem.Writer.Id).ShouldBe(("Run", "gone"));
        problem.Edits.ShouldBe([new Edit(setup.Cuirass, new SetName("Again"))]);
        setup.Session.Project.ShouldBeSameAs(before);
        setup.Session.Replay.AllOn[setup.Cuirass].ShouldBeEmpty();
    }

    [Fact]
    public void AnEditBelowOnARecordOnlyReadStalesTheLayer()
    {
        using var setup = new Setup();
        setup.Generate("run", setup.Run(null, setup.Cuirass, setup.Helmet));
        setup.Session.Edit(p => LayerOperations.Activate(p, Project.FirstLayer));

        setup.Session.Do([new AddRule(new Edit(setup.Boots, new SetName("Read")))]);

        setup.Session.StalenessOf("run").Reasons.ShouldBe([StaleReason.Records]);
    }

    [Fact]
    public void WhatAPatcherReadsThroughItsOwnModlistWhileAskedCountsForNoRecordAndSeesTheLoadOrder()
    {
        using var setup = new Setup();
        setup.Session.Do([new AddRule(new Edit(setup.Recipe, new SetLink(RecordLink.WorkbenchKeyword, setup.Bench)))]);
        setup.Reading.Indexing = true;

        var inputs = setup.Run(null, setup.Cuirass).Inputs;

        inputs.Below.ShouldNotBeNull().Types.ShouldBe(["Armor"]);
        setup.Reading.Indexed.ShouldNotBeNull().Link(RecordLink.WorkbenchKeyword).ShouldNotBe(setup.Bench);
    }

    [Fact]
    public void AWeaponEditedBelowLeavesARunThatReadOnlyArmorFreshAndACraftingRecipeEditedBelowStalesOnlyTheRunThatReadOne()
    {
        using var setup = new Setup();
        setup.Generate("armor", setup.Run(null, setup.Cuirass));
        setup.Reading.Crafting = true;
        setup.Generate("crafting", setup.Run(null, setup.Cuirass));
        setup.Session.Edit(p => LayerOperations.Activate(p, Project.FirstLayer));

        setup.Session.Do([new AddRule(new Edit(setup.Sword, new SetName("Blade")))]);

        setup.Session.StalenessOf("armor").Stale.ShouldBeFalse();
        setup.Session.StalenessOf("crafting").Stale.ShouldBeFalse();

        setup.Session.Do([new AddRule(new Edit(setup.Recipe, new SetLink(RecordLink.WorkbenchKeyword, setup.Bench)))]);

        setup.Session.Replay.AllOn[setup.Recipe].ShouldNotBeEmpty();
        setup.Session.StalenessOf("armor").Stale.ShouldBeFalse();
        setup.Session.StalenessOf("crafting").Reasons.ShouldBe([StaleReason.Records]);
    }

    [Fact]
    public void ALayerGoesStaleAndFreshAgainAsTheLayersBelowAreSwitchedOffAndOnReorderedDeletedAndTheirEditsUndoneRedoneAndItRunsAgain()
    {
        using var setup = new Setup();
        var session = setup.Session;
        session.Do([new AddRule(new Edit(setup.Cuirass, new SetField(RecordField.Weight, 3)))]);
        session.Edit(p => LayerOperations.Add(p, new RulesLayer("2", "Two", EspWriter.Id)));
        session.Do([new AddRule(new Edit(setup.Cuirass, new SetName("Two")))]);
        setup.Generate("run", setup.Run(null, setup.Cuirass));
        bool Stale() => session.StalenessOf("run").Stale;
        Stale().ShouldBeFalse();

        session.Edit(p => LayerOperations.SetEnabled(p, "2", false));
        Stale().ShouldBeTrue();
        session.Edit(p => LayerOperations.SetEnabled(p, "2", true));
        Stale().ShouldBeFalse();

        session.Edit(p => LayerOperations.MoveAbove(p, Project.FirstLayer, "2"));
        Stale().ShouldBeTrue();
        session.Edit(p => LayerOperations.MoveAbove(p, "2", Project.FirstLayer));
        Stale().ShouldBeFalse();

        session.Edit(p => LayerOperations.Delete(p, "2"));
        Stale().ShouldBeTrue();
        session.Undo();
        Stale().ShouldBeFalse();

        session.Edit(p => LayerOperations.Activate(p, "2"));
        session.Do([new AddRule(new Edit(setup.Cuirass, new SetField(RecordField.Value, 9)))]);
        Stale().ShouldBeTrue();
        session.Undo();
        Stale().ShouldBeFalse();
        session.Redo();
        Stale().ShouldBeTrue();

        var again = setup.Run("run", setup.Cuirass);
        session.Rerun("run", new GeneratedStep("Run", EspWriter.Id, session.Project.Layers.Single(l => l.Id == "run").Run! with { Inputs = again.Inputs }, []));
        Stale().ShouldBeFalse();
    }

    [Fact]
    public void ALayerAboveAGeneratedLayerTakingThePlaceOfATraitBelowItLeavesItFresh()
    {
        using var game = new SkyrimMo2();
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass");
        var patcher = new FakePatcher(
            "tags",
            [new FakeTrait("aid", r => [new Edit(r.FormKey, new SetName("[Aid]"))], "first"), new FakeTrait("chem", r => [new Edit(r.FormKey, new SetName("[Chem]"))], "first")],
            [new FakeRecipe("reads", _ => [])]);
        var session = new ProjectSession(GameData.Load(game.Write().Open().Source), Project.New("P", null), [patcher]);
        session.Do([new ApplyTrait("tags:aid", [cuirass.FormKey])]);
        var run = session.RunRecipes(session.Resolved([cuirass.FormKey]), new SuggestionAsk([.. session.Patchers.Recipes], Running: true), TestContext.Current.CancellationToken);
        var version = RecipeRunType.Of(session.Patchers).Single(t => t.Id == RecipeRunType.SuggestionsId).Version;
        var made = new LayerRun(RecipeRunType.SuggestionsId, version, new Dictionary<string, object>(), DateTimeOffset.UnixEpoch) { Inputs = run.Inputs };
        session.Generate("run", new GeneratedStep("Run", EspWriter.Id, made, []));
        session.StalenessOf("run").Stale.ShouldBeFalse();

        session.Edit(p => LayerOperations.Add(p, new RulesLayer("above", "Above", EspWriter.Id)));
        session.Do([new ApplyTrait("tags:chem", [cuirass.FormKey])]);

        session.Replay.AllOn[cuirass.FormKey].Select(e => e.Edit.Change).ShouldBe([new SetName("[Chem]")]);
        session.StalenessOf("run").Reasons.ShouldBeEmpty();
    }

    [Fact]
    public void ALayerTakingInTheWholeGoesStaleOnAnEditBelowIt()
    {
        using var setup = new Setup();
        setup.Session.Generate("synth", new GeneratedStep(
            "Synth", EspWriter.Id, new LayerRun("synthesis:x", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch) { Inputs = setup.Session.NewLayerInputs() }, []));
        setup.Session.StalenessOf("synth").Stale.ShouldBeFalse();
        setup.Session.Edit(p => LayerOperations.Activate(p, Project.FirstLayer));

        setup.Session.Do([new AddRule(new Edit(setup.Sword, new SetName("Blade")))]);

        setup.Session.StalenessOf("synth").Reasons.ShouldBe([StaleReason.Records]);
    }

    [Fact]
    public void ReopenedOnTheSameModlistALayerStaysFreshAndGoesStaleThroughTheLoadOrderWhenAPluginItNeverReadChangesAndThroughFilesWhenAnImportedFileDoes()
    {
        using var setup = new Setup();
        setup.Session.Do([new AddRule(new Edit(setup.Cuirass, new SetField(RecordField.Weight, 3)))]);
        setup.Generate("run", setup.Run(null, setup.Cuirass));
        var imported = LayerRun.Imported("import:rules", new Dictionary<string, object>()) with { Inputs = setup.Session.FileInputs(["meshes/armory/cuirass.nif"]) };
        setup.Session.Generate("import", new GeneratedStep("Import", EspWriter.Id, imported, []));
        setup.Session.Edit(p => LayerOperations.Activate(p, Project.FirstLayer));
        setup.Session.Do([new AddRule(new Edit(setup.Sword, new SetName("Blade")))]);
        setup.Session.StalenessOf("import").Stale.ShouldBeFalse();
        using var tree = new TempTree();
        ProjectFolder.Save(tree.Path("P"), setup.Session.Project);
        ProjectSession Reopened() => new(GameData.Load(setup.Modlist.Open().Source), ProjectFolder.Load(tree.Path("P")).Unwrap().Project, [setup.Reading]);

        var same = Reopened();
        same.StalenessOf("run").Stale.ShouldBeFalse();
        same.StalenessOf("import").Stale.ShouldBeFalse();

        setup.Other.Armors.AddNew("Gloves");
        setup.Other.WriteToBinary(setup.Game.Tree.Path("MO2/mods/Other/Other.esp"));
        setup.Game.Files("Meshes", "meshes/armory/cuirass.nif", "a bigger nif");
        var changed = Reopened();
        changed.StalenessOf("run").Reasons.ShouldBe([StaleReason.LoadOrder, StaleReason.Files]);
        changed.StalenessOf("import").Reasons.ShouldBe([StaleReason.Files]);
    }

    // an armory of armor, a weapon and a crafting recipe, a session reading it, and a Recipe reading the boots, a mesh named after the record, a folder
    // and, when asked to, the crafting recipe
    [Fact]
    public void ARunOnPluginsChangedSinceTheyWereReadIsStaleThenAndOnceTheProjectIsOpenedAgain()
    {
        using var setup = new Setup();
        setup.Generate("before", setup.Run(null, setup.Cuirass));
        setup.Session.StalenessOf("before").Stale.ShouldBeFalse();

        setup.Other.Armors.AddNew("Gloves");
        setup.Other.WriteToBinary(setup.Game.Tree.Path("MO2/mods/Other/Other.esp"));
        setup.Generate("after", setup.Run(null, setup.Cuirass));

        using var tree = new TempTree();
        ProjectFolder.Save(tree.Path("P"), setup.Session.Project);
        var again = new ProjectSession(GameData.Load(setup.Modlist.Open().Source), ProjectFolder.Load(tree.Path("P")).Unwrap().Project, [setup.Reading]);
        foreach (var layer in new[] { "before", "after" })
        {
            setup.Session.StalenessOf(layer).Reasons.ShouldBe([StaleReason.LoadOrder]);
            again.StalenessOf(layer).Reasons.ShouldBe([StaleReason.LoadOrder]);
        }
    }

    private sealed class Setup : IDisposable
    {
        public Setup()
        {
            var armory = Game.Mod("Armory");
            (Cuirass, Helmet, Boots) = (armory.Armors.AddNew("Cuirass").FormKey, armory.Armors.AddNew("Helmet").FormKey, armory.Armors.AddNew("Boots").FormKey);
            Sword = armory.Weapons.AddNew("Sword").FormKey;
            Recipe = armory.ConstructibleObjects.AddNew("Recipe").FormKey;
            Bench = armory.Keywords.AddNew("Bench").FormKey;
            Other = Game.Mod("Other");
            Other.Armors.AddNew("Cloak");
            Game.Files("Meshes", "meshes/armory/cuirass.nif", "nif");
            Game.Files("Meshes", "textures/armory/a.dds", "dds");
            Reading = new Reading(Boots, Recipe);
            Modlist = Game.Write();
            Session = new ProjectSession(GameData.Load(Modlist.Open().Source), Project.New("P", null), [Reading]);
            Session.Resolved([Cuirass, Helmet, Boots, Sword, Recipe]);
        }

        public SkyrimMo2 Game { get; } = new();

        public SkyrimMod Other { get; }

        public Modlist Modlist { get; }

        public FormKey Cuirass { get; }

        public FormKey Helmet { get; }

        public FormKey Boots { get; }

        public FormKey Sword { get; }

        public FormKey Recipe { get; }

        public FormKey Bench { get; }

        public Reading Reading { get; }

        public ProjectSession Session { get; }

        public RecipeRun Run(string? again, params FormKey[] records) =>
            Session.RunRecipes(Session.Resolved(records), new SuggestionAsk([.. Session.Patchers.Recipes], Running: true), null, again, TestContext.Current.CancellationToken);

        public void Generate(string id, RecipeRun run, IReadOnlyList<ProjectAction>? actions = null) => Session.Generate(id, new GeneratedStep(
            id, EspWriter.Id,
            new LayerRun(RecipeRunType.SuggestionsId, RecipeRunType.Of(Session.Patchers).Single(t => t.Id == RecipeRunType.SuggestionsId).Version, new Dictionary<string, object>(), DateTimeOffset.UnixEpoch)
            {
                Inputs = run.Inputs,
            },
            actions ?? []));

        public void Dispose() => Game.Dispose();
    }

    private sealed class Reading(FormKey other, FormKey recipe) : IPatcher
    {
        public PatcherManifest Manifest { get; } = new("reading", "Reading", new Version(1, 0), HostContract.Version);

        public bool Crafting { get; set; }

        // whether the Recipe reads the crafting recipe through the patcher's own modlist, as a session-wide index would
        public bool Indexing { get; set; }

        public IRecordContext? Indexed { get; private set; }

        public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) => PatcherOpening.Opened(new Session(modlist, this));

        private sealed class Session(IModlistContext modlist, Reading reading) : IPatcherSession
        {
            public IReadOnlyList<ITrait> Traits => [];

            public IReadOnlyList<IRecipe> Recipes { get; } = [new Recipe(modlist, reading)];
        }

        private sealed class Recipe(IModlistContext modlist, Reading reading) : IRecipe
        {
            IReadOnlySet<string> IRecipe.Traits { get; } = new HashSet<string>();

            public RecipeInfo Info { get; } = new("reads", "Reads");

            public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string> { "Armor" };

            public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask)
            {
                _ = ask.Modlist.Record(reading.Other, "Armor");
                if (reading.Crafting)
                {
                    _ = ask.Modlist.Record(reading.CraftingRecipe, "ConstructibleObject");
                }
                _ = ask.Modlist.FileExists($"meshes/armory/{record.EditorId}.nif");
                _ = ask.Modlist.FilesUnder("textures/armory").ToList();
                if (reading.Indexing)
                {
                    reading.Indexed = modlist.Record(reading.CraftingRecipe, "ConstructibleObject");
                }
                return [];
            }
        }

        private FormKey Other => other;

        private FormKey CraftingRecipe => recipe;
    }
}
