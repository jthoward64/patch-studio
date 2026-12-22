// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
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

/// <summary>What the session's runtime frameworks run again, and what they keep, as the project changes.</summary>
public sealed class RuntimeRunsTests
{
    [Fact]
    public void ARecordARecipeLooksUpIsOneObjectAcrossRunsSoTheFrameworksRunItOnce()
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Cuirass");
        var other = armory.Armors.AddNew("Other");
        var expanded = new ConcurrentDictionary<FormKey, int>();
        var session = new ProjectSession(GameData.Load(game.Write().Open().Source), Project.New("P", null), game.Tree.Path("project"), [new Looking(other.FormKey, expanded)]);
        var armor = session.Records.Kind("Armor");
        var asked = session.Contexts(armor, session.Records.Catalog(armor).Records.Where(r => r.FormKey != other.FormKey));
        var ask = new SuggestionAsk([.. session.Patchers.Recipes], Running: true);

        session.RunRecipes(asked, ask, TestContext.Current.CancellationToken);
        session.RunRecipes(asked, ask, TestContext.Current.CancellationToken);

        expanded[other.FormKey].ShouldBe(1);
        session.Modlist.Record(other.FormKey, "Armor").ShouldBeSameAs(session.Modlist.Record(other.FormKey, "Armor"));
    }

    [Fact]
    public void TakingAChangeBackAndDoingItAgainRunsNoFrameworkAgain()
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var cuirass = armory.Armors.AddNew("Cuirass");
        var expanded = new ConcurrentDictionary<FormKey, int>();
        var session = new ProjectSession(GameData.Load(game.Write().Open().Source), Project.New("P", null), game.Tree.Path("project"), [new Looking(cuirass.FormKey, expanded)]);
        var armor = session.Contexts(session.Records.Kind("Armor"), session.Records.Catalog(session.Records.Kind("Armor")).Records).Single();
        string? Named() => session.Effective([armor], TestContext.Current.CancellationToken).Single().Name;
        Named();

        session.Do([new AddRule(new Edit(cuirass.FormKey, new SetName("Plate")))]);
        Named().ShouldBe("Plate");
        session.Undo();
        Named().ShouldBeNull();
        session.Redo();
        Named().ShouldBe("Plate");

        expanded[cuirass.FormKey].ShouldBe(2);
    }

    [Fact]
    public void BelowALayerEditingWhatAFrameworkReadsOnlyRecordsOfTypesItCanChangeRunAgainAndTheyReadTheRecordsAsBelow()
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var cuirass = armory.Armors.AddNew("Cuirass");
        cuirass.Name = "Cuirass";
        var sword = armory.Weapons.AddNew("Sword");
        sword.Name = "Sword";
        var gem = armory.MiscItems.AddNew("Gem");
        gem.Name = "Gem";
        var expanded = new ConcurrentDictionary<FormKey, int>();
        var session = new ProjectSession(GameData.Load(game.Write().Open().Source), Project.New("P", null), game.Tree.Path("project"), [new Swords(expanded)]);
        session.AddLayer(_ => new RulesLayer("top", "Top", EspWriter.Id));
        session.Activate("top");
        session.Do([new AddRule(new Edit(sword.FormKey, new SetName("Blade")))]);
        session.Activate(Project.FirstLayer);
        IRecordContext Context(string type, FormKey record) =>
            session.Contexts(session.Records.Kind(type), session.Records.Catalog(session.Records.Kind(type)).Records.Where(r => r.FormKey == record)).Single();
        var (armor, misc) = (Context("Armor", cuirass.FormKey), Context("MiscItem", gem.FormKey));
        session.Effective([armor, misc], TestContext.Current.CancellationToken).Select(r => r.Name).ShouldBe(["Cuirass of Blade", "Gem of Blade"]);

        var run = session.RunRecipes([armor, misc], new SuggestionAsk([.. session.Patchers.Recipes], Running: true), TestContext.Current.CancellationToken);

        run.Made.OfType<AddRule>().ShouldBe(
            [new AddRule(new Edit(cuirass.FormKey, new SetName("As Cuirass of Sword"))), new AddRule(new Edit(gem.FormKey, new SetName("As Gem of Blade")))], ignoreOrder: true);
        (expanded[cuirass.FormKey], expanded[gem.FormKey]).ShouldBe((2, 1));
    }

    [Fact]
    public void AFrameworkReadingOtherRecordsRunsAgainOnlyWhenTheProjectCreatesOrEditsARecordOfATypeItReads()
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var cuirass = armory.Armors.AddNew("Cuirass");
        cuirass.Name = "Cuirass";
        armory.Weapons.AddNew("Sword").Name = "Sword";
        var expanded = new ConcurrentDictionary<FormKey, int>();
        var session = new ProjectSession(GameData.Load(game.Write().Open().Source), Project.New("P", null), game.Tree.Path("project"), [new Swords(expanded)]);
        var armor = session.Contexts(session.Records.Kind("Armor"), session.Records.Catalog(session.Records.Kind("Armor")).Records).Single();
        var (gem, blade) = (new FormKey(ProjectRecords.Plugin, 0x800), new FormKey(ProjectRecords.Plugin, 0x801));
        string? Named() => session.Effective([armor], TestContext.Current.CancellationToken).Single().Name;

        Named().ShouldBe("Cuirass of Sword");
        session.Do([new CreateRecord("MiscItem", gem, "PS_Gem"), new AddRule(new Edit(gem, new SetName("Gem")))]);
        Named().ShouldBe("Cuirass of Sword");
        session.Do([new AddRule(new Edit(gem, new SetName("Jewel")))]);
        Named().ShouldBe("Cuirass of Sword");
        expanded[cuirass.FormKey].ShouldBe(1);

        session.Do([new CreateRecord("Weapon", blade, "PS_Blade"), new AddRule(new Edit(blade, new SetName("Blade")))]);
        Named().ShouldBe("Cuirass of Sword,Blade");
        expanded[cuirass.FormKey].ShouldBe(2);
    }

    [Fact]
    public async Task RunAgainBelowALayerAFrameworkThatReadsOtherRecordsOnlyOnceItsLayerIsRebuiltReadsThemAsBelow()
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var cuirass = armory.Armors.AddNew("Cuirass");
        cuirass.Name = "Cuirass";
        var sword = armory.Weapons.AddNew("Sword");
        sword.Name = "Sword";
        var hood = armory.Armors.AddNew("Hood");
        var keyword = armory.Keywords.AddNew("Kw");
        var project = new Project(
            "P", null, [new RulesLayer("p", "Plugin", EspWriter.Id), new RulesLayer("f", "Lines", Lines.Id), new RulesLayer("top", "Top", EspWriter.Id)],
            [new LayerItem("p"), new LayerItem("f"), new LayerItem("top")]);
        var session = new ProjectSession(GameData.Load(game.Write().Open().Source), project, game.Tree.Path("project"), [new Lines()]);
        session.Do([new AddRule(new Edit(sword.FormKey, new SetName("Blade")))]);
        await session.Settled();
        session.Activate("f");
        using var hold = new ManualResetEventSlim();
        session.Rebuilding = () => hold.Wait(TestContext.Current.CancellationToken);
        session.Do([new AddRule(new Edit(hood.FormKey, new AddKeyword(new KeywordForm(keyword.FormKey))))]);
        var armor = session.Contexts(session.Records.Kind("Armor"), session.Records.Catalog(session.Records.Kind("Armor")).Records.Where(r => r.FormKey == cuirass.FormKey)).Single();
        var ask = new SuggestionAsk([.. session.Patchers.Recipes], Running: true);
        Named(session.RunRecipes([armor], ask, null, "top", TestContext.Current.CancellationToken)).ShouldBe(["As Cuirass"]);

        hold.Set();
        await session.Settled();

        Named(session.RunRecipes([armor], ask, null, "top", TestContext.Current.CancellationToken)).ShouldBe(["As Cuirass of Sword"]);
    }

    private static List<string> Named(RecipeRun run) => [.. run.Made.OfType<AddRule>().SelectMany(a => a.Rule.Changes).OfType<SetName>().Select(n => n.Name)];

    // a framework counting the records it runs on, and a Recipe looking up another armor by its form
    private sealed class Looking(FormKey other, ConcurrentDictionary<FormKey, int> expanded) : IPatcher
    {
        public PatcherManifest Manifest { get; } = new("looking", "Looking", new Version(1, 0), HostContract.Version);

        public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) => PatcherOpening.Opened(new Session(other, expanded));

        private sealed class Session(FormKey other, ConcurrentDictionary<FormKey, int> expanded) : IPatcherSession
        {
            public IReadOnlyList<ITrait> Traits => [];

            public IReadOnlyList<IRecipe> Recipes { get; } = [new Recipe(other)];

            public IReadOnlyList<IRuntimeLayer> RuntimeLayers { get; } = [new Counting(expanded)];
        }

        private sealed class Counting(ConcurrentDictionary<FormKey, int> expanded) : IRuntimeLayer
        {
            public RuntimeLayerInfo Info { get; } = new("counting", new HashSet<Type> { typeof(SetName) }, new RuntimeStage(ExtenderMessage.SkseDataLoaded, "counting.dll"));

            public IReadOnlyList<UnreadLines> Problems => [];

            public IEnumerable<RuntimeEdit> Expand(IRecordContext record)
            {
                expanded.AddOrUpdate(record.FormKey, 1, (_, n) => n + 1);
                return [];
            }
        }

        private sealed class Recipe(FormKey other) : IRecipe
        {
            IReadOnlySet<string> IRecipe.Traits { get; } = new HashSet<string>();

            public RecipeInfo Info { get; } = new("looks", "Looks");

            public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string> { "Armor" };

            public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) => [];

            public IEnumerable<Edit> Edits(IRecordContext record, RecipeAsk ask) =>
                [new Edit(record.FormKey, new SetName($"Beside {ask.Modlist.Record(other, "Armor")?.Name}"))];
        }
    }

    // names armors after every sword, as TNG reads armor addons to change armors, gives every misc item the name the first sword has, and a Recipe
    // naming each record as the records below leave it
    private sealed class Swords(ConcurrentDictionary<FormKey, int> expanded) : IPatcher
    {
        public PatcherManifest Manifest { get; } = new("swords", "Swords", new Version(1, 0), HostContract.Version);

        public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) => PatcherOpening.Opened(new Session(expanded));

        private sealed class Session(ConcurrentDictionary<FormKey, int> expanded) : IPatcherSession
        {
            public IReadOnlyList<ITrait> Traits => [];

            public IReadOnlyList<IRecipe> Recipes { get; } = [new Recipe()];

            public IReadOnlyList<IRuntimeLayer> RuntimeLayers { get; } = [new Naming(expanded)];
        }

        private sealed class Naming(ConcurrentDictionary<FormKey, int> expanded) : IRuntimeLayer
        {
            private IRuntimeRecords? _records;

            public RuntimeLayerInfo Info { get; } = new(
                "swords", new HashSet<Type> { typeof(SetName) }, new RuntimeStage(ExtenderMessage.SkseDataLoaded, "swords.dll"), Reads: new HashSet<string> { "Weapon" },
                ReadsChange: new HashSet<string> { "Armor" }, Types: new HashSet<string> { "Armor", "MiscItem" });

            public IReadOnlyList<UnreadLines> Problems => [];

            public void Connect(IRuntimeRecords records) => _records = records;

            public IEnumerable<RuntimeEdit> Expand(IRecordContext record)
            {
                expanded.AddOrUpdate(record.FormKey, 1, (_, n) => n + 1);
                var swords = record.RecordType == "Armor" ? string.Join(',', _records!.All("Weapon").Select(w => w.Name)) : "Blade";
                return [new RuntimeEdit(new Edit(record.FormKey, new SetName($"{record.Name} of {swords}")), new RuleSource("swords.ini", 1))];
            }
        }

        private sealed class Recipe : IRecipe
        {
            IReadOnlySet<string> IRecipe.Traits { get; } = new HashSet<string>();

            public RecipeInfo Info { get; } = new("names", "Names");

            public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string> { "Armor", "MiscItem" };

            public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) => [];

            public IEnumerable<Edit> Edits(IRecordContext record, RecipeAsk ask) => [new Edit(record.FormKey, new SetName($"As {record.Name}"))];
        }
    }

    // writes each keyword it is given as a line of a file under Lines/, and in game, once any such line is installed, names armors after every sword,
    // and a Recipe naming each record as the records below leave it
    private sealed class Lines : IPatcher
    {
        public const string Id = "lines";

        public PatcherManifest Manifest { get; } = new(Id, Id, new Version(1, 0), HostContract.Version);

        public RuleFilePlaces? RuleFilePlaces { get; } = new(["Lines"], []);

        public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) =>
            PatcherOpening.Opened(new Session(modlist.FilesUnder("Lines").Any(p => p.EndsWith("_lines.txt", StringComparison.OrdinalIgnoreCase))));

        private sealed class Session(bool lined) : IPatcherSession, IWriter
        {
            public WriterInfo Info { get; } = new(Id, Id);

            public IReadOnlyList<IWriter> Writers => [this];

            public IReadOnlyList<ITrait> Traits => [];

            public IReadOnlyList<IRecipe> Recipes { get; } = [new Naming()];

            public IReadOnlyList<IRuntimeLayer> RuntimeLayers { get; } = [new Layer(lined)];

            public bool CanExpress(Edit edit, IRecordContext target) => edit.Change is AddKeyword { Keyword: KeywordForm };

            public WriteResult Write(WriteRequest request)
            {
                var path = $"Lines/{request.Name}_lines.txt";
                request.Output.WriteLines(path, request.Edits.Select(e => $"{e.Target} {((KeywordForm)((AddKeyword)e.Change).Keyword).FormKey}"));
                return new([path], []);
            }
        }

        private sealed class Layer(bool lined) : IRuntimeLayer
        {
            private IRuntimeRecords? _records;

            public RuntimeLayerInfo Info { get; } = new(
                Id, new HashSet<Type> { typeof(SetName) }, new RuntimeStage(ExtenderMessage.SkseDataLoaded, "lines.dll"), Reads: lined ? new HashSet<string> { "Weapon" } : null,
                ReadsChange: new HashSet<string> { "Armor" }, Types: new HashSet<string> { "Armor" });

            public IReadOnlyList<UnreadLines> Problems => [];

            public void Connect(IRuntimeRecords records) => _records = records;

            public IEnumerable<RuntimeEdit> Expand(IRecordContext record) =>
                lined ? [new RuntimeEdit(new Edit(record.FormKey, new SetName($"{record.Name} of {string.Join(',', _records!.All("Weapon").Select(w => w.Name))}")), new RuleSource("lines.dll", 1))] : [];
        }

        private sealed class Naming : IRecipe
        {
            IReadOnlySet<string> IRecipe.Traits { get; } = new HashSet<string>();

            public RecipeInfo Info { get; } = new("names", "Names");

            public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string> { "Armor" };

            public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) => [];

            public IEnumerable<Edit> Edits(IRecordContext record, RecipeAsk ask) => [new Edit(record.FormKey, new SetName($"As {record.Name}"))];
        }
    }
}
