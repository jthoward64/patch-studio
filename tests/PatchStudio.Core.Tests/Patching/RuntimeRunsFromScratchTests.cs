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

/// <summary>What a session keeps of its frameworks' runs across changes gives what a session opened on the project as it stands works out from scratch.</summary>
public sealed class RuntimeRunsFromScratchTests
{
    private const string Tags = "tags";

    [Theory]
    [InlineData(1u)]
    [InlineData(7u)]
    [InlineData(42u)]
    [InlineData(1234u)]
    public async Task RandomEditsLayerChangesUndoAndCreatedRecordsLeaveEveryRecordAndEveryRunBelowALayerAsFromScratch(uint seed)
    {
        using var game = new SkyrimMo2("KwA", "KwB");
        var armory = game.Mod("Armory");
        foreach (var name in new[] { "Cuirass", "Boots", "Helmet", "Gloves" })
        {
            armory.Armors.AddNew(name).Name = name;
        }
        foreach (var name in new[] { "Sword", "Axe", "Bow" })
        {
            armory.Weapons.AddNew(name).Name = name;
        }
        foreach (var name in new[] { "Gem", "Coin" })
        {
            armory.MiscItems.AddNew(name).Name = name;
        }
        KeywordRef[] keywords = [new KeywordForm(game.Keyword("KwA")), new KeywordForm(game.Keyword("KwB"))];
        var data = GameData.Load(game.Write().Open().Source);
        var frameworks = new Frameworks(armory.Weapons.Single(w => w.EditorID == "Bow").FormKey);
        IPatcher[] patchers = [frameworks, frameworks.Readers];
        var session = new ProjectSession(data, Project.New("P", null), patchers);
        var random = new Lcg(seed);
        var (created, belowCompared, ask) = (0, 0, new SuggestionAsk([.. session.Patchers.Recipes], Running: true));
        string[] kinds = ["Armor", "Weapon", "MiscItem"];

        session.Edit(p => LayerOperations.Add(LayerOperations.Add(p, new RulesLayer("t", "T", Tags)), new RulesLayer("2", "2", EspWriter.Id)));

        for (var step = 0; step < 80; step++)
        {
            var project = session.Project;
            var layers = project.Layers;
            var active = layers.Single(l => l.Id == project.ActiveLayer);
            List<FormKey> records = [.. kinds.SelectMany(k => session.Catalog(session.Records.Kind(k)).Records.Select(r => r.FormKey))];
            var record = records[random.Next(records.Count)];
            var keyword = keywords[random.Next(2)];
            switch (random.Next(20))
            {
                case < 5 when active.Target == EspWriter.Id:
                    session.Do([new AddRule(new Edit(record, new SetName($"N{step}")))]);
                    break;
                case < 9:
                    // refused where the active layer's writer cannot express it
                    var refused = Record.Exception(() => session.Do([new AddRule(new Edit(record, random.Next(4) == 0 ? new RemoveKeyword(keyword) : new AddKeyword(keyword)))]));
                    (refused is null or InexpressibleStepException).ShouldBeTrue(refused?.ToString());
                    break;
                case 9:
                    var id = LayerOperations.NewId(project);
                    session.Edit(p => LayerOperations.Activate(LayerOperations.Add(p, new RulesLayer(id, id, random.Next(2) == 0 ? EspWriter.Id : Tags)), id));
                    break;
                case 10 or 11:
                    session.Edit(p => LayerOperations.Activate(p, layers[random.Next(layers.Count)].Id));
                    break;
                case 12:
                    var toggled = layers[random.Next(layers.Count)].Id;
                    session.Edit(p => LayerOperations.SetEnabled(p, toggled, !p.Stack.SelectMany(Flatten).Single(i => i.Layer == toggled).Enabled));
                    break;
                case 13:
                    var moved = layers[random.Next(layers.Count)].Id;
                    session.Edit(p => LayerOperations.MoveWithin(p, moved, random.Next(2) == 0 ? -1 : 1));
                    break;
                case 14 or 15 when active.Target == EspWriter.Id:
                    var made = new FormKey(ProjectRecords.Plugin, 0x800u + (uint)created);
                    session.Do(
                    [
                        new CreateRecord(kinds[2 - Math.Max(0, random.Next(5) - 2)], made, $"PS_Made{created++}"), new AddRule(new Edit(made, new SetName($"Made{step}"))),
                        new AddRule(new Edit(made, new AddKeyword(keyword))),
                    ]);
                    break;
                case 16 or 17 when session.CanUndo:
                    session.Undo();
                    break;
                case 18 when session.CanRedo:
                    session.Redo();
                    break;
                case 19 when active.Target == EspWriter.Id && records.Any(r => r.ModKey == ProjectRecords.Plugin):
                    var own = records.Where(r => r.ModKey == ProjectRecords.Plugin).ToList();
                    session.Do([new AddRule(new Edit(own[random.Next(own.Count)], new SetName($"Own{step}")))]);
                    break;
                case 19 when active.Target == Tags:
                    // a line no framework reading across records reads the record of, which still renames the echo
                    var item = session.Catalog(session.Records.Kind("MiscItem")).Records[0].FormKey;
                    session.Do([new AddRule(new Edit(item, new AddKeyword(keyword)))]);
                    break;
                default:
                    session.Edit(p => LayerOperations.Activate(p, layers[random.Next(layers.Count)].Id));
                    break;
            }
            await session.Settled();
            // the session asked as the editor asks: what some records are now, then a run below a layer
            var asked = Contexts(session, kinds).Where(_ => random.Next(3) != 0).ToList();
            _ = session.Effective(asked, TestContext.Current.CancellationToken);
            var again = session.Project.Layers[random.Next(session.Project.Layers.Count)].Id;
            var context = $"seed {seed}, step {step}, below {again}";

            var scratch = new ProjectSession(data, session.Project, patchers);
            await scratch.Settled();
            Shown(session.Effective(Contexts(session, kinds), TestContext.Current.CancellationToken))
                .ShouldBe(Shown(scratch.Effective(Contexts(scratch, kinds), TestContext.Current.CancellationToken)), context);
            Made(session.RunRecipes(Contexts(session, kinds), ask, null, again, TestContext.Current.CancellationToken))
                .ShouldBe(Made(scratch.RunRecipes(Contexts(scratch, kinds), new SuggestionAsk([.. scratch.Patchers.Recipes], Running: true), null, again, TestContext.Current.CancellationToken)),
                    context);
            // the layers below as a project of their own, whose live records are what a run below the layer reads
            var lower = LayerOperations.Below(session.Project, again, session.LayerOrder);
            var below = new ProjectSession(data, lower, patchers);
            await below.Settled();
            var kept = Contexts(below, kinds).Select(r => r.FormKey).ToHashSet();
            // frameworks reading across records still list a record only layers above create, and a framework layer above still gives what it
            // gives its echo, so such a run is left out
            var above = session.Project.Enabled(session.LayerOrder).Except(lower.Enabled(session.LayerOrder)).Any(l => l.Target == Tags && l.Rules.Count > 0);
            if (!above && Contexts(session, kinds).All(r => kept.Contains(r.FormKey) || r.RecordType == "MiscItem"))
            {
                Made(session.RunRecipes([.. Contexts(session, kinds).Where(r => kept.Contains(r.FormKey))], ask, null, again, TestContext.Current.CancellationToken))
                    .ShouldBe(Made(below.RunRecipes(Contexts(below, kinds), new SuggestionAsk([.. below.Patchers.Recipes], Running: true), null, again, TestContext.Current.CancellationToken)),
                        context + " against the layers below alone");
                belowCompared++;
            }
        }
        belowCompared.ShouldBeGreaterThan(8);
    }

    private static IEnumerable<LayerItem> Flatten(StackItem item) => item is LayerItem layer ? [layer] : ((FolderItem)item).Items.SelectMany(Flatten);

    private static List<string> Made(RecipeRun run) => [.. run.Made.Select(a => a is AddRule add ? $"{add.Rule.Filter} {string.Join(';', add.Rule.Changes)}" : a.ToString())];

    private static List<IRecordContext> Contexts(ProjectSession session, string[] kinds) =>
        [.. kinds.SelectMany(k => session.Contexts(session.Records.Kind(k), session.Catalog(session.Records.Kind(k)).Records))];

    private static List<string> Shown(IReadOnlyList<IRecordContext> records) =>
        [.. records.Select(r => $"{r.FormKey} {r.Name} [{string.Join(',', r.Keywords.Select(k => k.ToString()).Order(StringComparer.Ordinal))}]")];

    // four frameworks in game order: one giving armors and weapons the keywords its rule files name and naming an echo after them, one naming armors after the weapons as the first
    // leaves them, one naming misc items after the armors as those two leave them, and one marking armors and weapons with a keyword; a Recipe naming
    // each record as the layers below leave it
    private sealed class Frameworks(FormKey echo) : IPatcher
    {
        public PatcherManifest Manifest { get; } = new(Tags, "Tags", new Version(1, 0), HostContract.Version);

        public RuleFilePlaces? RuleFilePlaces { get; } = new(["Lines"], []);

        public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) => PatcherOpening.Opened(new Session(modlist, echo));

        /// <summary>The frameworks after the first, in a patcher of their own so a framework layer edit opens only the first again.</summary>
        public IPatcher Readers { get; } = new ReadersPatcher();

        private static RuntimeStage Stage(string dll) => new(ExtenderMessage.SkseDataLoaded, dll);

        private static RuntimeEdit Named(IRecordContext record, string name) => new(new Edit(record.FormKey, new SetName(name)), new RuleSource("frameworks.ini", 1));

        private static string Tally(IRecordContext record) => $"{record.Name}{record.Keywords.Count}";

        private sealed class Session(IModlistContext modlist, FormKey echo) : IPatcherSession, IWriter
        {
            public WriterInfo Info { get; } = new(Tags, "Tags");

            public IReadOnlyList<IWriter> Writers => [this];

            public IReadOnlyList<ITrait> Traits => [];

            public IReadOnlyList<IRuntimeLayer> RuntimeLayers => field ??= [new Lines(Read(), echo)];

            public bool CanExpress(Edit edit, IRecordContext target) => edit.Change is AddKeyword { Keyword: KeywordForm } or RemoveKeyword { Keyword: KeywordForm };

            public WriteResult Write(WriteRequest request)
            {
                var path = $"Lines/{request.Name}.txt";
                request.Output.WriteLines(path, request.Edits.Select(e => e.Change switch
                {
                    AddKeyword { Keyword: KeywordForm add } => $"{e.Target} + {add.FormKey}",
                    RemoveKeyword { Keyword: KeywordForm remove } => $"{e.Target} - {remove.FormKey}",
                    _ => throw new InvalidOperationException(),
                }));
                return new([path], []);
            }

            private List<(FormKey Record, bool Adds, FormKey Keyword)> Read() =>
            [
                .. modlist.FilesUnder("Lines").Order(StringComparer.OrdinalIgnoreCase).SelectMany(path =>
                {
                    using var reader = new StreamReader(modlist.OpenFile(path)!);
                    return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries)
                        .Select(line => line.Split(' ') is [var record, var sign, var keyword] ? (FormKey.Factory(record), sign == "+", FormKey.Factory(keyword)) : throw new FormatException(line))
                        .ToList();
                }),
            ];
        }

        private sealed class ReadersPatcher : IPatcher, IPatcherSession
        {
            public PatcherManifest Manifest { get; } = new("readers", "Readers", new Version(1, 0), HostContract.Version);

            public IReadOnlyList<ITrait> Traits => [];

            public IReadOnlyList<IRecipe> Recipes { get; } = [new Recipe()];

            public IReadOnlyList<IRuntimeLayer> RuntimeLayers { get; } = [new Swords(), new Tallies(), new Marks()];

            public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) => PatcherOpening.Opened(new ReadersPatcher());
        }

        // the echo is named after how many lines there are, which the project's own Edits never show
        private sealed class Lines(List<(FormKey Record, bool Adds, FormKey Keyword)> lines, FormKey echo) : IRuntimeLayer
        {
            public RuntimeLayerInfo Info { get; } = new(
                "Lines", new HashSet<Type> { typeof(AddKeyword), typeof(RemoveKeyword), typeof(SetName) }, Stage("a.dll"), Types: new HashSet<string> { "Armor", "Weapon" });

            public IReadOnlyList<string> Problems => [];

            public IEnumerable<RuntimeEdit> Expand(IRecordContext record) => record.RecordType == "MiscItem" ? [] :
            [
                .. Of(record.FormKey).Select(l => new RuntimeEdit(
                    new Edit(record.FormKey, l.Adds ? new AddKeyword(new KeywordForm(l.Keyword)) : new RemoveKeyword(new KeywordForm(l.Keyword))), new RuleSource("Lines", 1))),
                .. record.FormKey == echo ? [Named(record, $"{record.Name}{lines.Count}")] : Array.Empty<RuntimeEdit>(),
            ];

            public bool ExpandsAsBefore(IRuntimeLayer before, IRecordContext record, IReadOnlyList<RuntimeEdit> expanded) =>
                before is Lines old && old.Of(record.FormKey).SequenceEqual(Of(record.FormKey)) && (record.FormKey != echo || old.Count == Count);

            private int Count => lines.Count;

            private IEnumerable<(FormKey Record, bool Adds, FormKey Keyword)> Of(FormKey record) => lines.Where(l => l.Record == record);
        }

        private sealed class Swords : IRuntimeLayer
        {
            private IRuntimeRecords? _records;

            public RuntimeLayerInfo Info { get; } = new(
                "Swords", new HashSet<Type> { typeof(SetName) }, Stage("b.dll"), Reads: new HashSet<string> { "Weapon" }, ReadsChange: new HashSet<string> { "Armor" },
                Types: new HashSet<string> { "Armor" });

            public IReadOnlyList<string> Problems => [];

            public void Connect(IRuntimeRecords records) => _records = records;

            public IEnumerable<RuntimeEdit> Expand(IRecordContext record) =>
                record.RecordType == "Armor" ? [Named(record, $"{record.Name} of {string.Join(',', _records!.All("Weapon").Select(Tally))}")] : [];
        }

        private sealed class Tallies : IRuntimeLayer
        {
            private IRuntimeRecords? _records;

            public RuntimeLayerInfo Info { get; } = new(
                "Tallies", new HashSet<Type> { typeof(SetName) }, Stage("c.dll"), Reads: new HashSet<string> { "Armor" }, ReadsChange: new HashSet<string> { "MiscItem" },
                Types: new HashSet<string> { "MiscItem" });

            public IReadOnlyList<string> Problems => [];

            public void Connect(IRuntimeRecords records) => _records = records;

            public IEnumerable<RuntimeEdit> Expand(IRecordContext record) =>
                record.RecordType == "MiscItem" ? [Named(record, $"{record.Name} by {string.Join(',', _records!.All("Armor").Select(Tally))}")] : [];
        }

        private sealed class Marks : IRuntimeLayer
        {
            public RuntimeLayerInfo Info { get; } = new("Marks", new HashSet<Type> { typeof(SetName) }, Stage("d.dll"), Types: new HashSet<string> { "Armor", "Weapon" });

            public IReadOnlyList<string> Problems => [];

            public IEnumerable<RuntimeEdit> Expand(IRecordContext record) => record.RecordType != "MiscItem" && record.Keywords.Count > 0 ? [Named(record, record.Name + "*")] : [];
        }

        private sealed class Recipe : IRecipe
        {
            IReadOnlySet<string> IRecipe.Traits { get; } = new HashSet<string>();

            public RecipeInfo Info { get; } = new("names", "Names");

            public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string> { "Armor", "Weapon", "MiscItem" };

            public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) => [];

            public IEnumerable<Edit> Edits(IRecordContext record, RecipeAsk ask) => [new Edit(record.FormKey, new SetName($"As {Tally(record)} {record.Name}"))];
        }
    }
}
