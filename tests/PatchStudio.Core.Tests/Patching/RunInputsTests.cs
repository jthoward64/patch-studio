// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class RunInputsTests
{
    [Fact]
    public void ARunKeepsWhatEachRecordsRecipesReadWithFingerprintsAndItsLayerKeepsThemThroughTheFolder()
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var cuirass = armory.Armors.AddNew("Cuirass");
        var boots = armory.Armors.AddNew("Boots");
        var helmet = armory.Armors.AddNew("Helmet");
        game.Files("Meshes", "meshes/armory/cuirass.nif", "nif");
        game.Files("Meshes", "textures/armory/a.dds", "dds");
        var patcher = new Reading(boots.FormKey);
        var session = new ProjectSession(GameData.Load(game.Write().Open().Source), Project.New("P", null), [patcher]);
        var armor = session.Records.Kind("Armor");
        var records = session.Contexts(armor, session.Records.Catalog(armor).Records.Where(r => r.FormKey != boots.FormKey));

        var run = session.RunRecipes(records, new SuggestionAsk([.. session.Patchers.Recipes], Running: true), TestContext.Current.CancellationToken);

        var inputs = run.Inputs;
        inputs.Asked.Keys.ShouldBe([cuirass.FormKey, helmet.FormKey], ignoreOrder: true);
        var asked = inputs.Asked[cuirass.FormKey];
        asked.Forms.ShouldBe([boots.FormKey, cuirass.FormKey], ignoreOrder: true);
        asked.Files.ShouldBe(["meshes/armory/Cuirass.nif"], StringComparer.OrdinalIgnoreCase);
        asked.Listings.ShouldBe(["textures/armory"]);
        asked.LoadOrder.ShouldBeTrue();
        inputs.Asked[helmet.FormKey].Files.ShouldBe(["meshes/armory/Helmet.nif"], StringComparer.OrdinalIgnoreCase);
        inputs.Files["meshes/armory/cuirass.nif"].ShouldStartWith("Meshes|3|");
        inputs.Files["meshes/armory/helmet.nif"].ShouldBeEmpty();
        inputs.Forms[boots.FormKey].ShouldStartWith("Armory.esp|");
        inputs.Listings.ShouldContainKey("textures/armory");
        inputs.LoadOrder.ShouldNotBeNull();

        using var tree = new TempTree();
        var layer = new RulesLayer("r", "Run", PatchStudio.Core.Export.EspWriter.Id, [], []) { Run = new LayerRun("t", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch) { Inputs = inputs } };
        ProjectFolder.Save(tree.Path("P"), new Project("P", null, [layer], [new LayerItem("r")], "r"));
        ProjectFolder.Load(tree.Path("P")).Unwrap().Project.Layers.Single().Run!.Inputs.SameAs(inputs).ShouldBeTrue();
    }

    [Fact]
    public void AGeneratedLayerGoesStaleForTheRecordsWhoseReadsALayerBelowChangesAndRunningThoseAgainKeepsTheRest()
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var cuirass = armory.Armors.AddNew("Cuirass");
        var boots = armory.Armors.AddNew("Boots");
        var helmet = armory.Armors.AddNew("Helmet");
        var session = new ProjectSession(GameData.Load(game.Write().Open().Source), Project.New("P", null), [new Reading(boots.FormKey)]);
        var ask = new SuggestionAsk([.. session.Patchers.Recipes], Running: true);
        RecipeRun Run(string? again, params FormKey[] records) => session.RunRecipes(session.Resolved(records), ask, null, again, TestContext.Current.CancellationToken);
        var first = Run(null, cuirass.FormKey, helmet.FormKey);
        var made = new LayerRun(RecipeRunType.SuggestionsId, "x", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch);
        var tag = new AddRule(new Edit(cuirass.FormKey, new SetName("Tagged")));
        session.Generate("run", new GeneratedStep("Run", PatchStudio.Core.Export.EspWriter.Id, made with { Inputs = first.Inputs }, [tag]));

        var fresh = session.StalenessOf("run");
        (fresh.Reasons.Single(), fresh.Records.Count).ShouldBe((StaleReason.Generator, 2));
        session.Edit(p => LayerOperations.Rerun(p, "run", p.Layers.Single(l => l.Id == "run").Rules, [], p.Layers.Single(l => l.Id == "run").Run! with { Version = $"reading@{new Version(1, 0)}" }));
        session.StalenessOf("run").Stale.ShouldBeFalse();

        session.Edit(p => LayerOperations.Activate(p, Project.FirstLayer));
        session.Do([new AddRule(new Edit(cuirass.FormKey, new SetField(RecordField.Weight, 3)))]);

        var stale = session.StalenessOf("run");
        (stale.Reasons.Single(), stale.Records.Single()).ShouldBe((StaleReason.Records, cuirass.FormKey));
        var again = Run("run", cuirass.FormKey);
        var rerun = session.Project.Layers.Single(l => l.Id == "run").Run! with { Inputs = again.Inputs, Ran = DateTimeOffset.UnixEpoch.AddDays(1) };
        session.Rerun("run", new GeneratedStep("Run", PatchStudio.Core.Export.EspWriter.Id, rerun, [new AddRule(new Edit(cuirass.FormKey, new SetName("Again")))]), new HashSet<FormKey> { cuirass.FormKey });

        session.StalenessOf("run").Stale.ShouldBeFalse();
        var layer = session.Project.Layers.Single(l => l.Id == "run");
        layer.Run!.Inputs.Asked.Keys.ShouldBe([cuirass.FormKey, helmet.FormKey], ignoreOrder: true);
        session.Replay.AllOn[cuirass.FormKey].Select(e => e.Edit.Change).OfType<SetName>().ShouldBe([new SetName("Again")]);
        session.Undo();
        session.Replay.AllOn[cuirass.FormKey].Select(e => e.Edit.Change).OfType<SetName>().ShouldBe([new SetName("Tagged")]);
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
        session.Generate("run", new GeneratedStep("Run", PatchStudio.Core.Export.EspWriter.Id, made, []));
        session.StalenessOf("run").Stale.ShouldBeFalse();

        session.Edit(p => LayerOperations.Add(p, new RulesLayer("above", "Above", PatchStudio.Core.Export.EspWriter.Id)));
        session.Do([new ApplyTrait("tags:chem", [cuirass.FormKey])]);

        session.Replay.AllOn[cuirass.FormKey].Select(e => e.Edit.Change).ShouldBe([new SetName("[Chem]")]);
        session.StalenessOf("run").Reasons.ShouldBeEmpty();
    }

    // a Recipe reading another record, a mesh named after the record, a folder listing and the load order
    private sealed class Reading(FormKey other) : IPatcher
    {
        public PatcherManifest Manifest { get; } = new("reading", "Reading", new Version(1, 0), HostContract.Version);

        public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) => PatcherOpening.Opened(new Session(modlist, other));

        private sealed class Session(IModlistContext modlist, FormKey other) : IPatcherSession
        {
            public IReadOnlyList<ITrait> Traits => [];

            public IReadOnlyList<IRecipe> Recipes { get; } = [new Recipe(modlist, other)];
        }

        private sealed class Recipe(IModlistContext modlist, FormKey other) : IRecipe
        {
            IReadOnlySet<string> IRecipe.Traits { get; } = new HashSet<string>();

            public RecipeInfo Info { get; } = new("reads", "Reads");

            public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string> { "Armor" };

            public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask)
            {
                _ = modlist.Record(other, "Armor");
                _ = modlist.FileExists($"meshes/armory/{record.EditorId}.nif");
                _ = modlist.FilesUnder("textures/armory").ToList();
                _ = modlist.LoadOrder.Count;
                return [];
            }
        }
    }
}
