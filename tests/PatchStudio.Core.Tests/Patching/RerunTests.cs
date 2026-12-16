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

        public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) => PatcherOpening.Opened(new Session(modlist, boots, tag, copy, seen));

        private sealed class Session(IModlistContext modlist, FormKey boots, FormKey tag, FormKey copy, FormKey seen) : IPatcherSession
        {
            public IReadOnlyList<ITrait> Traits { get; } = [new FakeKeywordTrait("tagged", tag), new FakeKeywordTrait("copied", copy)];

            public IReadOnlyList<IRecipe> Recipes { get; } = [new Recipe(modlist, boots, tag, seen)];
        }

        private sealed class Recipe(IModlistContext modlist, FormKey boots, FormKey tag, FormKey seen) : IRecipe
        {
            IReadOnlySet<string> IRecipe.Traits { get; } = new HashSet<string> { "linking:tagged", "linking:copied" };

            public RecipeInfo Info { get; } = new("link", "Link");

            public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string> { "Armor" };

            public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) =>
                record.FormKey == boots ? [new Suggestion("linking:tagged", "boots")]
                : modlist.Record(boots, "Armor") is { } linked && (linked.Keywords.Contains(tag) || linked.Keywords.Contains(seen)) ? [new Suggestion("linking:copied", "linked")]
                : [];
        }
    }
}
