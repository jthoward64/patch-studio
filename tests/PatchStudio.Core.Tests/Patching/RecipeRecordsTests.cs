// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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

/// <summary>Records a Recipe run makes through <see cref="RecipeAsk.Records"/>.</summary>
public sealed class RecipeRecordsTests
{
    [Fact]
    public void ARunMakesTheRecordsItsRecipesAskForOnceEachEditsThemExportsThemAndARerunKeepsTheirFormKeys()
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var cuirass = armory.Armors.AddNew("Cuirass");
        var boots = armory.Armors.AddNew("Boots");
        var other = armory.Armors.AddNew("Other");
        var session = new ProjectSession(GameData.Load(game.Write().Open().Source), Project.New("P", null), game.Tree.Path("project"), [new Making(other.FormKey)]);
        session.Do([new CreateRecord("Keyword", new FormKey(ProjectRecords.Plugin, 0x800), "PS_Taken")]);
        var armor = session.Records.Kind("Armor");
        var ask = new SuggestionAsk([.. session.Patchers.Recipes], Running: true);
        RecipeRun Run(string? again) => session.RunRecipes(
            session.Contexts(armor, session.Records.Catalog(armor).Records.Where(r => r.FormKey != other.FormKey)), ask, null, again, TestContext.Current.CancellationToken);

        var made = Run(null).Made;

        var created = made.OfType<CreateRecord>().ToList();
        created.Select(c => (c.RecordType, c.EditorId)).ShouldBe([("MiscItem", "PS_ScrapBoots"), ("MiscItem", "PS_ScrapCuirass"), ("Keyword", "PS_Shared")]);
        made.Take(3).ShouldAllBe(a => a is CreateRecord);
        created.Select(c => c.Record.ID).ShouldNotContain(0x800u);
        var shared = created.Single(c => c.EditorId == "PS_Shared").Record;
        made.OfType<AddRule>().ShouldBe(
            [
                new AddRule(new Edit(cuirass.FormKey, new AddKeyword(new KeywordForm(shared)))),
                new AddRule(new Edit(boots.FormKey, new AddKeyword(new KeywordForm(shared)))),
                new AddRule(new Edit(created.Single(c => c.EditorId == "PS_ScrapCuirass").Record, new SetName("Scrap of Cuirass"))),
                new AddRule(new Edit(created.Single(c => c.EditorId == "PS_ScrapBoots").Record, new SetName("Scrap of Boots"))),
            ],
            ignoreOrder: true);

        session.Generate("r", new GeneratedStep("Making", EspWriter.Id, new LayerRun("making", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch), made));
        using var tree = new TempTree();
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out").Problems.ShouldBeEmpty();
        using (var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE))
        {
            written.MiscItems.Select(m => m.Name?.String).ShouldBe(["Scrap of Boots", "Scrap of Cuirass"], ignoreOrder: true);
            var keyword = written.Keywords.Single(k => k.EditorID == "PS_Shared");
            written.Armors.Select(a => a.Keywords!.Single().FormKey).ShouldAllBe(k => k == keyword.FormKey);
        }

        var again = Run("r").Made.OfType<CreateRecord>().ToList();
        again.Select(c => (c.EditorId, c.Record)).ShouldBe(created.Select(c => (c.EditorId, c.Record)));
    }

    [Fact]
    public void ARecipeRunAndSynthesisSeeTheIdsAnExportInTheSessionPlacedAsTaken()
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Cuirass");
        var other = armory.Armors.AddNew("Other");
        var session = new ProjectSession(GameData.Load(game.Write().Open().Source), Project.New("P", null), game.Tree.Path("project"), [new Making(other.FormKey)]);
        var gone = new FormKey(ProjectRecords.Plugin, ProjectRecords.First(GameRelease.SkyrimSE, null));
        session.Do([new CreateRecord("Keyword", gone, "PS_Gone")]);
        using var tree = new TempTree();
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out").Problems.ShouldBeEmpty();
        session.Do([new RemoveRecord(gone)]);
        var armor = session.Records.Kind("Armor");

        var made = session.RunRecipes(
            session.Contexts(armor, session.Records.Catalog(armor).Records.Where(r => r.FormKey != other.FormKey)), new SuggestionAsk([.. session.Patchers.Recipes], Running: true),
            null, null, TestContext.Current.CancellationToken).Made.OfType<CreateRecord>().ToList();

        made.ShouldNotBeEmpty();
        made.Select(c => c.Record).ShouldNotContain(gone);
        StableAllocator.For(session.Project, session.Modlist.Release).GetNextFormKey().ShouldNotBe(gone);
    }

    [Fact]
    public void AskingForAnEditorIdTheProjectHasGivesItsRecordWithoutMakingAnotherAndAnotherTypeIsRefused()
    {
        var project = Project.New("P", null);
        var had = new FormKey(ProjectRecords.Plugin, 0x900);
        project = project with { Layers = [project.Layers.Single() with { Created = [new CreateRecord("Keyword", had, "PS_Had")] }] };
        var records = new RunRecords(project, GameRelease.SkyrimSE, null);

        records.Make("Keyword", "PS_Had").ShouldBe(had);
        Should.Throw<ArgumentException>(() => records.Make("MiscItem", "PS_Had"));
        records.Make("Keyword", "PS_New").ID.ShouldBe(ProjectRecords.First(GameRelease.SkyrimSE, null));
        records.Created.Select(c => c.EditorId).ShouldBe(["PS_New"]);
        records.Holds(had).ShouldBeTrue();
    }

    // a shared keyword for every armor, a scrap item named after each, and Edits the run must drop
    private sealed class Making(FormKey other) : IPatcher
    {
        public PatcherManifest Manifest { get; } = new("making", "Making", new Version(1, 0), HostContract.Version);

        public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) => PatcherOpening.Opened(new Session(other));

        private sealed class Session(FormKey other) : IPatcherSession
        {
            public IReadOnlyList<ITrait> Traits => [];

            public IReadOnlyList<IRecipe> Recipes { get; } = [new Recipe(other)];
        }

        private sealed class Recipe(FormKey other) : IRecipe
        {
            IReadOnlySet<string> IRecipe.Traits { get; } = new HashSet<string>();

            public RecipeInfo Info { get; } = new("makes", "Makes");

            public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string> { "Armor" };

            public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) => [];

            public IEnumerable<Edit> Edits(IRecordContext record, RecipeAsk ask)
            {
                var made = ask.Records!;
                var shared = made.Make("Keyword", "PS_Shared");
                var scrap = made.Make("MiscItem", $"PS_Scrap{record.EditorId}");
                return
                [
                    new Edit(record.FormKey, new AddKeyword(new KeywordForm(shared))),
                    new Edit(scrap, new SetName($"Scrap of {record.EditorId}")),
                    new Edit(other, new SetName("Not asked about")),
                ];
            }
        }
    }
}
