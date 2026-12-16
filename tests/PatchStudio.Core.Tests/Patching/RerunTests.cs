// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

/// <summary>A generated layer's Recipes asked again, on the records as the layers below it leave them.</summary>
public sealed class RerunTests
{
    [Fact]
    public void RunningALayerAgainOnAnUnchangedProjectSuggestsWhatItDidAndReadsLinkedRecordsWithoutItsOwnEdits()
    {
        using var setup = new Setup();
        var first = setup.Run(null, setup.Cuirass, setup.Boots);
        setup.Generate(first, first.Inputs);

        var again = setup.Run("run", setup.Cuirass, setup.Boots);

        Suggested(again).ShouldBe(Suggested(first));
        Suggested(first).ShouldBe([("linking:tagged", setup.Boots)]);
    }

    [Fact]
    public void ALinkedRecordTheLastRunDidNotReadIsReadAsTheLayersBelowLeaveIt()
    {
        using var setup = new Setup();
        setup.Generate(setup.Run(null, setup.Cuirass, setup.Boots), RunInputs.None);
        setup.Session.Edit(p => LayerOperations.Activate(p, Project.FirstLayer));

        Suggested(setup.Run("run", setup.Cuirass)).ShouldBeEmpty();

        setup.Session.Do([new AddRule(new Edit(setup.Boots, new AddKeyword(new KeywordForm(setup.Seen))))]);

        Suggested(setup.Run("run", setup.Cuirass)).ShouldBe([("linking:copied", setup.Cuirass)]);
    }

    [Fact]
    public void ANewRunReadsTheRecordsItIsAskedAboutAndThoseTheyLinkToThroughTheActiveLayerAndNotTheLayersAboveIt()
    {
        using var setup = new Setup();
        setup.Session.Edit(p => LayerOperations.Add(p, new RulesLayer("top", "Top", EspWriter.Id)));
        setup.Session.Do([new AddRule(new Edit(setup.Boots, new AddKeyword(new KeywordForm(setup.Seen))))]);
        Suggested(setup.Run(null, setup.Cuirass)).ShouldBe([("linking:copied", setup.Cuirass)]);

        setup.Session.Edit(p => LayerOperations.Activate(p, Project.FirstLayer));

        Suggested(setup.Run(null, setup.Cuirass)).ShouldBeEmpty();
    }

    [Fact]
    public void SuggestionsInTheEditorReadLinkedRecordsAsANewRunDoesThroughTheActiveLayer()
    {
        using var setup = new Setup();
        var cuirass = setup.Session.Resolved([setup.Cuirass]);
        List<(string, FormKey)> Shown() =>
            [.. setup.Session.Suggest(cuirass, TestContext.Current.CancellationToken).SelectMany(s => s.Records.Select(r => (s.Trait.QualifiedName, r))).Order()];
        Shown().ShouldBeEmpty();

        setup.Session.Do([new AddRule(new Edit(setup.Boots, new AddKeyword(new KeywordForm(setup.Seen))))]);

        Shown().ShouldBe([("linking:copied", setup.Cuirass)]);
        Shown().ShouldBe(Suggested(setup.Run(null, setup.Cuirass)));
        setup.Session.Edit(p => LayerOperations.Add(p, new RulesLayer("top", "Top", EspWriter.Id)));
        setup.Session.Do([new AddRule(new Edit(setup.Boots, new RemoveKeyword(new KeywordForm(setup.Seen))))]);
        Shown().ShouldBeEmpty();
        setup.Session.Edit(p => LayerOperations.Activate(p, Project.FirstLayer));
        Shown().ShouldBe([("linking:copied", setup.Cuirass)]);
    }

    [Fact]
    public void ARerunSeesOnlyTheRecordsTheLayersBelowItCreateAndItsOwnKeepTheirFormKeys()
    {
        using var game = new SkyrimMo2();
        var cuirass = game.Mod("Armory").Armors.AddNew("MadeCuirass").FormKey;
        var making = new Making();
        var session = new ProjectSession(GameData.Load(game.Write().Open().Source), Project.New("P", null), [making]);
        var low = new CreateRecord("Keyword", new FormKey(ProjectRecords.Plugin, 0x900), "PS_Low");
        session.Do([low]);
        RecipeRun Run(string? again) =>
            session.RunRecipes(session.Resolved([cuirass]), new SuggestionAsk([.. session.Patchers.Recipes], Running: true), null, again, TestContext.Current.CancellationToken);
        var first = Run(null);
        session.Generate("run", new GeneratedStep(
            "Run", EspWriter.Id, new LayerRun(RecipeRunType.SuggestionsId, "x", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch), RecipeRuns.Actions([first])));
        var own = first.Made.OfType<CreateRecord>().Single().Record;
        session.Edit(p => LayerOperations.Add(p, new RulesLayer("top", "Top", EspWriter.Id)));
        session.Do([new CreateRecord("Keyword", new FormKey(ProjectRecords.Plugin, 0x901), "PS_High")]);
        making.Seen.Clear();

        var again = Run("run");

        making.Seen.ShouldBe([low.Record]);
        again.Made.OfType<CreateRecord>().Single().Record.ShouldBe(own);
    }

    [Fact]
    public void ARecipeAskedSeesTheRecordsAndKeywordsTheLayersBelowAddAmongEachTypesAndItsRunCountsThoseTypesRead()
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var cuirass = armory.Armors.AddNew("UsedCuirass").FormKey;
        var boots = armory.Armors.AddNew("UsedBoots").FormKey;
        var tag = armory.Keywords.AddNew("UsedTag").FormKey;
        var listing = new Listing();
        var session = new ProjectSession(GameData.Load(game.Write().Open().Source), Project.New("P", null), [listing]);
        var made = new CreateRecord("Keyword", new FormKey(ProjectRecords.Plugin, 0x900), "PS_Listed");
        session.Do([made, new AddRule(new Edit(cuirass, new AddKeyword(new KeywordForm(tag))))]);

        var run = session.RunRecipes(session.Resolved([cuirass, boots]), new SuggestionAsk([.. session.Patchers.Recipes], Running: true), TestContext.Current.CancellationToken);

        listing.Forms.ShouldContain(made.Record);
        listing.Used.ShouldContain(tag);
        run.Inputs.Below.ShouldNotBeNull().Types.ShouldBe(["Armor", "Keyword", "MiscItem"], ignoreOrder: true);
        // one modlist for every ask of the run, so what a patcher keeps by it lasts the run
        listing.Asked.Distinct().ShouldHaveSingleItem();
    }

    private static List<(string, FormKey)> Suggested(RecipeRun run) =>
        [.. run.Suggestions.SelectMany(s => s.Records.Select(r => (s.Trait.QualifiedName, r))).Order()];

    // a cuirass and boots; the Recipe tags the boots, and copies onto the cuirass when the boots carry the tag or Seen
    private sealed class Setup : IDisposable
    {
        private readonly SkyrimMo2 _game = new();

        public Setup()
        {
            var armory = _game.Mod("Armory");
            var (tag, copy, seen) = (armory.Keywords.AddNew("LinkTag"), armory.Keywords.AddNew("LinkCopy"), armory.Keywords.AddNew("LinkSeen"));
            var (cuirass, boots) = (armory.Armors.AddNew("LinkCuirass"), armory.Armors.AddNew("LinkBoots"));
            (Cuirass, Boots, Seen) = (cuirass.FormKey, boots.FormKey, seen.FormKey);
            Session = new ProjectSession(GameData.Load(_game.Write().Open().Source), Project.New("P", null), [new Linking(Boots, tag.FormKey, copy.FormKey, Seen)]);
        }

        public FormKey Cuirass { get; }

        public FormKey Boots { get; }

        public FormKey Seen { get; }

        public ProjectSession Session { get; }

        public RecipeRun Run(string? again, params FormKey[] records) =>
            Session.RunRecipes(Session.Resolved(records), new SuggestionAsk([.. Session.Patchers.Recipes], Running: true), null, again, TestContext.Current.CancellationToken);

        public void Generate(RecipeRun run, RunInputs inputs) => Session.Generate("run", new GeneratedStep(
            "Run", EspWriter.Id, new LayerRun(RecipeRunType.SuggestionsId, "x", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch) { Inputs = inputs },
            RecipeRuns.Actions([run])));

        public void Dispose() => _game.Dispose();
    }

    private sealed class Linking(FormKey boots, FormKey tag, FormKey copy, FormKey seen) : IPatcher
    {
        public PatcherManifest Manifest { get; } = new("linking", "Linking", new Version(1, 0), HostContract.Version);

        public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) => PatcherOpening.Opened(new Session(boots, tag, copy, seen));

        private sealed class Session(FormKey boots, FormKey tag, FormKey copy, FormKey seen) : IPatcherSession
        {
            public IReadOnlyList<ITrait> Traits { get; } = [new FakeKeywordTrait("tagged", tag), new FakeKeywordTrait("copied", copy)];

            public IReadOnlyList<IRecipe> Recipes { get; } = [new Recipe(boots, tag, seen)];
        }

        private sealed class Recipe(FormKey boots, FormKey tag, FormKey seen) : IRecipe
        {
            IReadOnlySet<string> IRecipe.Traits { get; } = new HashSet<string> { "linking:tagged", "linking:copied" };

            public RecipeInfo Info { get; } = new("link", "Link");

            public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string> { "Armor" };

            public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) =>
                record.FormKey == boots ? [new Suggestion("linking:tagged", "boots")]
                : ask.Modlist.Record(boots, "Armor") is { } linked && (linked.Keywords.Contains(tag) || linked.Keywords.Contains(seen)) ? [new Suggestion("linking:copied", "linked")]
                : [];
        }
    }

    // makes a keyword of its own for each record, noting the project's keywords it sees
    private sealed class Making : IPatcher
    {
        public PatcherManifest Manifest { get; } = new("making", "Making", new Version(1, 0), HostContract.Version);

        public System.Collections.Concurrent.ConcurrentBag<FormKey> Seen { get; } = [];

        public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) => PatcherOpening.Opened(new Session(new Recipe(Seen)));

        private sealed class Session(IRecipe recipe) : IPatcherSession
        {
            public IReadOnlyList<IRecipe> Recipes { get; } = [recipe];
        }

        private sealed class Recipe(System.Collections.Concurrent.ConcurrentBag<FormKey> seen) : IRecipe
        {
            IReadOnlySet<string> IRecipe.Traits { get; } = new HashSet<string>();

            public RecipeInfo Info { get; } = new("makes", "Makes");

            public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string> { "Armor" };

            public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) => [];

            public IEnumerable<Edit> Edits(IRecordContext record, RecipeAsk ask)
            {
                foreach (var form in ask.Modlist.Made("Keyword"))
                {
                    seen.Add(form);
                }
                return [new Edit(record.FormKey, new AddKeyword(new KeywordForm(ask.Records!.Make("Keyword", "PS_Own"))))];
            }
        }
    }

    // notes the keywords its ask lists, the keywords used on armor, and asks for the misc items the layers below make
    private sealed class Listing : IPatcher, IPatcherSession, IRecipe
    {
        public PatcherManifest Manifest { get; } = new("listing", "Listing", new Version(1, 0), HostContract.Version);

        public IReadOnlyList<FormKey> Forms { get; private set; } = [];

        public IReadOnlyCollection<FormKey> Used { get; private set; } = [];

        public System.Collections.Concurrent.ConcurrentBag<IModlistContext> Asked { get; } = [];

        public IReadOnlyList<IRecipe> Recipes => [this];

        IReadOnlySet<string> IRecipe.Traits { get; } = new HashSet<string>();

        public RecipeInfo Info { get; } = new("lists", "Lists");

        public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string> { "Armor" };

        public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) => PatcherOpening.Opened(this);

        public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask)
        {
            Asked.Add(ask.Modlist);
            Forms = ask.Modlist.FormsOf("Keyword") ?? [];
            Used = [.. ask.Modlist.KeywordsUsedOn("Armor")?.Keys ?? []];
            _ = ask.Modlist.Made("MiscItem");
            return [];
        }
    }
}
