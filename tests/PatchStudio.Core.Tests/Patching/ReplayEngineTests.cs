// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ReplayEngineTests
{
    private static readonly FormKey Heavy = FakeRecords.Keyword("EngineHeavy");
    private static readonly FormKey Light = FakeRecords.Keyword("EngineLight");
    private static readonly FormKey Gone = new(FakeRecords.Mod.ModKey, 0xFFFFF0);

    private readonly List<Core.Records.RecordContext> _armors =
    [
        FakeRecords.Armor("EngineIronCuirass", "Iron Cuirass"),
        FakeRecords.Armor("EngineIronBoots", "Iron Boots", Heavy),
        FakeRecords.Armor("EngineRobe", "Mage Robe"),
        FakeRecords.Armor("EngineHood", "Leather Hood", Light),
        FakeRecords.Armor("EngineSteelPlate", "Steel Plate", Heavy),
        FakeRecords.Armor("EngineCirclet", "Iron Circlet"),
    ];

    private readonly List<Core.Records.RecordContext> _weapons =
    [
        Weapon("EngineIronSword", "Iron Sword", Heavy),
        Weapon("EngineSteelPlateAxe", "Steel Plate Axe"),
        Weapon("EngineBow", "Hunting Bow", Light),
    ];

    // made or taken away as records the project creates would be, one of each type so a step over both types finds the other type's records elsewhere
    private readonly Core.Records.RecordContext _made = FakeRecords.Armor("EngineMade", "Iron Made");
    private readonly Core.Records.RecordContext _madeWeapon = Weapon("EngineMadeSword", "Iron Made Sword");
    private readonly Core.Records.RecordContext _list = FakeRecords.Armor("EngineList", "List");
    private bool _madeExists;

    // not found until some change, as a record a later read finds without the project making it again
    private readonly Core.Records.RecordContext _late = FakeRecords.Armor("EngineLate", "Iron Late");
    private bool _lateFound;

    // an armor whose keywords cannot be read while a change is to fail
    private readonly IRecordContext _fragile;
    private bool _failing;

    public ReplayEngineTests() => _fragile = Throwing.Wrap(FakeRecords.Armor("EngineFragile", "Iron Fragile", Heavy), "get_Keywords", () => _failing ? new InvalidOperationException("unreadable keywords") : null);

    [Theory]
    [InlineData(1u)]
    [InlineData(2u)]
    [InlineData(3u)]
    [InlineData(4u)]
    public void AnyChangeKeepsTheReplayAsReplayingEveryActionFromNothingWould(uint seed)
    {
        var random = new Lcg(seed);
        var sessions = Sessions();
        // two layers, the second one a framework applies, so edits land in either and the stack is reordered and a layer switched off and on between them
        var history = new ProjectHistory(new Project(
            "P", null, [new RulesLayer("1", "One", EspWriter.Id), new RulesLayer("2", "Two", Lines.Id)], [new LayerItem("1"), new LayerItem("2")]));
        var engine = new ReplayEngine(Find, null, OfType);
        var previous = engine.Apply([], sessions, []);
        var (undos, redos, recreations, partial, failures, recoveries) = (0, 0, 0, 0, 0, 0);
        var afterFailure = false;
        var writing = 0;
        for (var n = 0; n < 400; n++)
        {
            IReadOnlyCollection<FormKey> recreated = [];
            // a change that fails is taken back as a session takes it back: the history and the records the project creates as they were, the replay forgotten
            var (mark, made, late) = (history.Marked(), _madeExists, _lateFound);
            _failing = random.Next(8) == 0;
            switch (random.Next(10))
            {
                case 0 or 1 when history.CanUndo:
                    history.Undo();
                    undos++;
                    break;
                case 2 or 3 when history.CanRedo:
                    history.Redo();
                    redos++;
                    break;
                case 5 when !_lateFound && n > 100:
                    _lateFound = true;
                    break;
                case 6:
                    history.Do(history.Current with { Stack = [.. history.Current.Stack.Reverse()] });
                    break;
                case 7 when random.Next(2) == 0:
                    history.Do(history.Current with { Stack = [.. history.Current.Stack.Cast<LayerItem>().Select(l => l.Layer == "2" ? l with { Enabled = !l.Enabled } : l)] });
                    break;
                case 4:
                    _madeExists = !_madeExists;
                    recreated = [_made.FormKey, _madeWeapon.FormKey];
                    recreations++;
                    break;
                default:
                    var layer = random.Next(2) == 0 ? "1" : "2";
                    var edited = history.Current;
                    foreach (var _ in Enumerable.Range(0, 1 + random.Next(2)))
                    {
                        edited = LayerEdits.Apply(edited, layer, [Action(random, edited.Layers.Single(l => l.Id == layer).Rules)]);
                    }
                    history.Do(edited);
                    break;
            }

            ReplayResult result;
            try
            {
                result = engine.Apply(history.Current.Actions(TestOrder.Plain), sessions, recreated);
            }
            catch (InvalidOperationException e) when (e.Message == "unreadable keywords")
            {
                history.Restore(mark);
                engine.Forget();
                (_madeExists, _lateFound, _failing, afterFailure) = (made, late, false, true);
                failures++;
                continue;
            }
            _failing = false;
            var fresh = new ReplayEngine(Find, null, OfType).Apply(history.Current.Actions(TestOrder.Plain), sessions, []);

            Same(result, fresh, $"seed {seed} step {n}");
            // after runs of changes long enough that some are worked out on the way
            if (n % 37 == 36)
            {
                SamePrints(result, fresh, $"seed {seed} step {n}");
            }
            result.Rules.ShouldBe(ProjectReplay.Rules(history.Current.Actions(TestOrder.Plain)), $"seed {seed} step {n}");
            // after a failure the engine replays from nothing
            (result.Changed is null).ShouldBe(afterFailure, $"seed {seed} step {n}");
            recoveries += afterFailure ? 1 : 0;
            if (result.Changed is { } changed)
            {
                Differing(previous, result).ShouldBeSubsetOf(changed, $"seed {seed} step {n}");
                partial++;
            }
            afterFailure = false;
            var some = _armors.Concat(_weapons).Where(_ => random.Next(3) == 0).Select(a => a.FormKey).ToHashSet();
            var trial = engine.Trial(history.Current.Actions(TestOrder.Plain), sessions, some, LayerMasks.None);
            foreach (var record in some)
            {
                Pairs(trial.Traits.GetValueOrDefault(record)).ShouldBe(Pairs(fresh.Traits.GetValueOrDefault(record)), $"seed {seed} step {n} trial {record}");
            }
            previous = result;
            writing += result.Written.Count > 0 && result.Edits.Count > 0 ? 1 : 0;
        }

        _lateFound.ShouldBeTrue();
        writing.ShouldBeGreaterThan(100);
        (undos, redos, recreations).ShouldSatisfyAllConditions(() => undos.ShouldBeGreaterThan(40), () => redos.ShouldBeGreaterThan(10), () => recreations.ShouldBeGreaterThan(20));
        failures.ShouldBeGreaterThan(5);
        partial.ShouldBe(400 - failures - recoveries);
    }

    [Fact]
    public void OtherPatchersReplayEveryRecord()
    {
        var engine = new ReplayEngine(Find, null, OfType);
        var tagged = new Rule(new RecordTypeIs("Armor"), [new HasTrait("p:tag")]);
        var before = engine.Apply([new AddRule(tagged)], Sessions(), []);

        var after = engine.Apply([new AddRule(tagged)], PatcherSessions.Open([], null!), []);

        before.Edits.Count.ShouldBe(OfType("Armor").Count());
        after.Changed.ShouldBeNull();
        after.Edits.ShouldBeEmpty();
        after.Problems.ShouldBe([new TraitMissing("p:tag")]);
    }

    [Fact]
    public void EditsOnARecordFromSeveralOthersApplyInTheOrderOfTheStepsMakingThem()
    {
        var sessions = PatcherSessions.Open(
            [new FakePatcher("n", [new FakeTrait("low", _ => [new Edit(_list.FormKey, new SetName("Low"))]), new FakeTrait("high", _ => [new Edit(_list.FormKey, new SetName("High"))])])], null!);
        Rule On(int armor, Change change) => new(new FormIs(_armors[armor].FormKey), [change]);

        var result = new ReplayEngine(Find, null, OfType).Apply(
            [new AddRule(On(0, new SetName("Mine"))), new AddRule(On(1, new HasTrait("n:low"))), new AddRule(On(0, new HasTrait("n:high")))], sessions, []);

        Change[] steps = [new SetName("Low"), new SetName("High")];
        result.EditsOn[_list.FormKey].Select(e => e.Edit.Change).ShouldBe(steps);
        result.Edits.Where(e => e.Edit.Target == _list.FormKey).Select(e => e.Edit.Change).ShouldBe(steps);
    }

    [Fact]
    public void APatcherFailingOnARecordIsAProblemNamingBothOnceWhileOtherPatchersEditsStay()
    {
        var broken = new FakePatcher("b", [new FakeTrait("tag", _ => [])],
            expand: (record, _) => record.FormKey == _armors[1].FormKey ? throw new InvalidOperationException("bad trait") : []);
        var sessions = PatcherSessions.Open([broken, new FakePatcher("p", [new FakeKeywordTrait("light", Light)])], null!);
        var both = new Rule(new AnyOf([new FormIs(_armors[0].FormKey), new FormIs(_armors[1].FormKey)]), [new HasTrait("b:tag"), new HasTrait("p:light")]);
        // its filter reads the record with the Traits before it in force
        var after = new Rule(new AllOf([new FormIs(_armors[1].FormKey), new HasKeyword(new KeywordForm(Light))]), [new SetName("Seen")]);

        var result = new ReplayEngine(Find, null, OfType).Apply([new AddRule(both), new AddRule(after)], sessions, []);

        result.Problems.ShouldBe([new TraitsFailed("b", _armors[1].FormKey, "Armor", new Failed("bad trait"))]);
        result.EditsOn[_armors[1].FormKey].Select(e => e.Edit.Change).ShouldBe([new AddKeyword(new KeywordForm(Light)), new SetName("Seen")]);
    }

    [Fact]
    public void ATrialOfAnEarlierReplayListsRecordsByTypeAsTheyWereForIt()
    {
        var sessions = Sessions();
        var engine = new ReplayEngine(Find, null, OfType);
        var tagged = new Rule(new RecordTypeIs("Armor"), [new HasTrait("p:tag")]);
        _madeExists = true;
        var earlier = engine.Apply([new AddRule(tagged)], sessions, [_made.FormKey]);
        _madeExists = false;
        engine.Apply([new AddRule(tagged)], sessions, [_made.FormKey]);

        var trial = engine.Trial([new AddRule(tagged)], sessions, new HashSet<FormKey> { _made.FormKey }, LayerMasks.None, earlier);

        trial.State.Outcomes.ShouldContainKey(_made.FormKey);
        trial.State.Outcomes[_made.FormKey].Order.Ordinal.ShouldBe(earlier.State.Outcomes[_made.FormKey].Order.Ordinal);
    }

    [Fact]
    public void ATrialOfAnEarlierReplayAsASessionPublishesItListsRecordsByTypeAsTheyWereForIt()
    {
        var sessions = Sessions();
        var engine = new ReplayEngine(Find, null, OfType);
        var tagged = new Rule(new RecordTypeIs("Armor"), [new HasTrait("p:tag")]);
        _madeExists = true;
        engine.Apply([], sessions, []);
        var earlier = engine.Apply([new AddRule(tagged)], sessions, [_made.FormKey]).With([new TraitMissing("p:other")]).Touching([_made.FormKey]);
        earlier.Changed.ShouldNotBeNull();
        _madeExists = false;
        engine.Apply([new AddRule(tagged)], sessions, [_made.FormKey]);

        var trial = engine.Trial([new AddRule(tagged)], sessions, new HashSet<FormKey> { _made.FormKey }, LayerMasks.None, earlier);

        trial.State.Outcomes.ShouldContainKey(_made.FormKey);
        trial.State.Outcomes[_made.FormKey].Order.Ordinal.ShouldBe(earlier.State.Outcomes[_made.FormKey].Order.Ordinal);
    }

    [Fact]
    public void ARuleNamingManyRecordsOrdersTheirEditsAndProblemsAsItNamesThem()
    {
        List<Core.Records.RecordContext> armors = [.. Enumerable.Range(0, 40).Select(i => FakeRecords.Armor($"EngineMany{i}", $"Many {i}"))];
        List<FormKey> named = [.. Enumerable.Range(0, 80).Select(i => i * 37 % 80).Select(i => i < 40 ? armors[i].FormKey : new FormKey(FakeRecords.Mod.ModKey, 0xFFFF00 + (uint)i))];
        var engine = new ReplayEngine(k => armors.Find(a => a.FormKey == k), null, t => t == "Armor" ? armors : []);

        var result = engine.Apply([new AddRule(new Rule(new AnyOf([.. named.Select(f => new FormIs(f))]), [new SetName("Many")]))], Sessions(), []);

        result.Edits.Select(e => e.Edit.Target).ShouldBe(named.Where(f => armors.Exists(a => a.FormKey == f)));
        result.Problems.OfType<RecordGone>().Select(p => p.Record).ShouldBe(named.Where(f => !armors.Exists(a => a.FormKey == f)));
    }

    [Fact]
    public void ARuleAddedForATypeRunsEachRecordOnlyFromTheFirstStepThatChangesIt()
    {
        var sessions = Sessions();
        var engine = new ReplayEngine(Find, null, OfType);
        var named = new Rule(new FormIs(_armors[0].FormKey), [new SetName("Plate")]);
        var plated = new Rule(new AllOf([new RecordTypeIs("Armor"), new TextMatches(TextSource.Name, TextMatch.Contains, "Plate", TextCase.Exact)]), [new HasTrait("p:heavy")]);
        engine.Apply([new AddRule(named)], sessions, []);

        var result = engine.Apply([new AddRule(named), new AddRule(plated)], sessions, []);

        result.Traits.Keys.ShouldBe([_armors[0].FormKey, _armors[4].FormKey], ignoreOrder: true);
        result.Changed.ShouldBe([_armors[0].FormKey, _armors[4].FormKey], ignoreOrder: true);
    }

    [Fact]
    public void ASplitInALayerAReorderedLayerAndADisabledOneReplayOnlyTheRecordsTheirOwnRulesReach()
    {
        var replayed = new HashSet<FormKey>();
        var sessions = PatcherSessions.Open([new FakePatcher("c", [new FakeTrait("counted", r =>
        {
            lock (replayed)
            {
                replayed.Add(r.FormKey);
            }
            return [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Suffix, "[C]"))];
        })])], null!);
        Rule On(int armor) => new(new FormIs(_armors[armor].FormKey), [new HasTrait("c:counted")]);
        var project = new Project(
            "P", null,
            [
                new RulesLayer("one", "One", EspWriter.Id, [On(0), On(1), On(2)], []),
                new RulesLayer("two", "Two", EspWriter.Id, [On(3), On(4)], []),
                new RulesLayer("three", "Three", EspWriter.Id, [On(5)], []),
            ],
            [new LayerItem("one"), new LayerItem("two"), new LayerItem("three")]);
        var engine = new ReplayEngine(Find, null, OfType);
        engine.Apply(project.Actions(TestOrder.Plain), sessions, []);
        HashSet<FormKey> Replayed(Project changed)
        {
            replayed.Clear();
            var result = engine.Apply(changed.Actions(TestOrder.Plain), sessions, []);
            HashSet<FormKey> counted = [.. replayed];
            Same(result, new ReplayEngine(Find, null, OfType).Apply(changed.Actions(TestOrder.Plain), sessions, []), "the change");
            return counted;
        }

        var split = project.Layers[0].Rules[1];
        project = LayerEdits.Apply(project, "one", [new ReplaceRule(split, [split, split with { Changes = [new HasTrait("c:counted"), new SetName("Split")] }])]);
        Replayed(project).ShouldBe([_armors[1].FormKey]);
        project = project with { Stack = [new LayerItem("one"), new LayerItem("three"), new LayerItem("two")] };
        Replayed(project).ShouldBe([_armors[5].FormKey]);
        project = project with { Stack = [new LayerItem("one"), new LayerItem("three"), new LayerItem("two", Enabled: false)] };
        Replayed(project).ShouldBeEmpty();
        project = project with { Stack = [new LayerItem("one"), new LayerItem("three"), new LayerItem("two")] };
        Replayed(project).ShouldBe([_armors[3].FormKey, _armors[4].FormKey], ignoreOrder: true);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ARecordFailingToReplayFailsTheChangeWithItsOwnException(bool problem)
    {
        Exception thrown = problem ? new ProblemException(new Failed("the name cannot be read")) : new InvalidOperationException("the name cannot be read");
        var broken = Throwing.Wrap(_armors[0], "get_Name", () => thrown);
        List<IRecordContext> listed = [broken, .. _armors.Skip(1)];
        var engine = new ReplayEngine(k => listed.FirstOrDefault(r => r.FormKey == k), null, t => t == "Armor" ? listed : []);
        var named = new Rule(new AllOf([new RecordTypeIs("Armor"), new TextMatches(TextSource.Name, TextMatch.Contains, "Iron", TextCase.Exact)]), [new HasTrait("p:tag")]);

        var failed = Should.Throw<Exception>(() => engine.Apply([new AddRule(named)], Sessions(), []));

        failed.ShouldBeSameAs(thrown);
        Failures.Of(failed).ShouldBe(problem ? ((ProblemException)thrown).Problem : new Failed("the name cannot be read"));
    }

    private ProjectAction Action(Lcg random, IReadOnlyList<Rule> live)
    {
        return random.Next(8) switch
        {
            0 when live.Count > 0 => new RemoveRule(random.Next(2) == 0 ? live[random.Next(live.Count)] : live[random.Next(live.Count)] with { }),
            1 when live.Count > 0 => new ReplaceRule(live[random.Next(live.Count)], [.. Enumerable.Range(0, 1 + random.Next(3)).Select(_ => Rule(random))]),
            2 => new SetFlag((FlagKind)random.Next(3), [Some(random)]),
            3 when live.Count > 0 => new AddRule(live[random.Next(live.Count)]),
            _ => new AddRule(Rule(random)),
        };
    }

    private Rule Rule(Lcg random)
    {
        IReadOnlyList<Change> changes = [.. Enumerable.Range(0, 1 + random.Next(2)).Select(_ => Change(random))];
        RuleFilter filter = random.Next(11) switch
        {
            9 => new AnyOf([new RecordTypeIs("Armor"), new RecordTypeIs("Weapon")]),
            10 => new AllOf([new AnyOf([new RecordTypeIs("Weapon"), new RecordTypeIs("Armor")]), Condition(random)]),
            0 or 1 => new FormIs(Some(random)),
            2 => new AnyOf([new FormIs(Some(random)), new FormIs(Some(random)), new FormIs(Gone)]),
            3 => new AllOf([new AnyOf([new FormIs(Some(random)), new FormIs(Some(random))]), Condition(random)]),
            4 => new RecordTypeIs("Armor"),
            5 => new HasKeyword(new KeywordForm(Heavy)),
            _ => new AllOf([new RecordTypeIs("Armor"), Condition(random)]),
        };
        return new Rule(filter, changes);
    }

    // conditions an earlier step can make true or false
    private static RuleFilter Condition(Lcg random) => random.Next(5) switch
    {
        0 => new HasKeyword(new KeywordForm(Heavy)),
        1 => new HasKeyword(new KeywordForm(Light)),
        2 => new Negated(new HasKeyword(new KeywordForm(Heavy))),
        3 => new TextMatches(TextSource.Name, TextMatch.Contains, "Iron", TextCase.Exact),
        _ => new TextMatches(TextSource.Name, TextMatch.Contains, "Plate", TextCase.Exact),
    };

    private static Change Change(Lcg random) => random.Next(10) switch
    {
        0 => new HasTrait("p:heavy"),
        1 => new HasTrait("p:light", "p:recipe"),
        2 => new HasTrait("p:tag"),
        3 => new HasTrait("p:list"),
        4 => new HasTrait("gone:trait"),
        5 => new NotTrait(random.Next(2) == 0 ? "p:heavy" : "p:list"),
        6 => new NotTrait("p:tag"),
        7 => new SetName(random.Next(2) == 0 ? "Steel Plate" : "Cloth"),
        8 => new AddKeyword(new KeywordForm(random.Next(2) == 0 ? Heavy : Light)),
        _ => new RemoveKeyword(new KeywordForm(Heavy)),
    };

    private FormKey Some(Lcg random) => random.Next(9) switch
    {
        8 => _fragile.FormKey,
        0 => random.Next(3) switch { 0 => _made.FormKey, 1 => _madeWeapon.FormKey, _ => _late.FormKey },
        1 => _weapons[random.Next(_weapons.Count)].FormKey,
        _ => _armors[random.Next(_armors.Count)].FormKey,
    };

    // the weight Traits share a group, and the list Trait puts each record it applies to on another record
    private PatcherSessions Sessions() => PatcherSessions.Open(
        [
            new FakePatcher("p", [
                new FakeTrait("heavy", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(Heavy)))], exclusiveGroup: "weight"),
                new FakeTrait("light", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(Light)))], exclusiveGroup: "weight"),
                new FakeTrait("tag", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Prefix, "[T]"))]),
                new FakeTrait("list", r => [new Edit(_list.FormKey, new AddToFormList(r.FormKey)), new Edit(r.FormKey, new SetName("Listed"))]),
            ]),
            new FakePatcher("lines", [], layers: [new Lines()], writers: [new Lines()]),
        ],
        null!);

    private IRecordContext? Find(FormKey key) =>
        key == _made.FormKey || key == _madeWeapon.FormKey ? (_madeExists ? (key == _made.FormKey ? _made : _madeWeapon) : null)
        : key == _list.FormKey ? _list
        : key == _late.FormKey ? (_lateFound ? _late : null)
        : key == _fragile.FormKey ? _fragile
        : _armors.Concat(_weapons).FirstOrDefault(a => a.FormKey == key);

    private IEnumerable<IRecordContext> OfType(string type) => type switch
    {
        "Armor" => [.. _armors, _fragile, .. _madeExists ? [_made] : Array.Empty<IRecordContext>()],
        "Weapon" => [.. _weapons, .. _madeExists ? [_madeWeapon] : Array.Empty<IRecordContext>()],
        _ => [],
    };

    private static Core.Records.RecordContext Weapon(string editorId, string name, params FormKey[] keywords) => FakeRecords.Add(mod =>
    {
        var weapon = mod.Weapons.AddNew(editorId);
        weapon.Name = name;
        weapon.Keywords = [.. keywords.Select(k => new FormLink<IKeywordGetter>(k))];
        return new Core.Records.RecordContext(weapon, "Weapon", weapon.FormKey.ModKey, _ => null);
    });

    private static void Same(ReplayResult kept, ReplayResult fresh, string at)
    {
        kept.Edits.ShouldBe(fresh.Edits, at);
        var flat = kept.Edits.ToLookup(e => e.Edit.Target);
        kept.EditsOn.Select(g => g.Key).ShouldBe(flat.Select(g => g.Key), ignoreOrder: true, at);
        foreach (var on in flat)
        {
            kept.EditsOn[on.Key].ShouldBe(on, at);
        }
        kept.EditsOn.Select(g => g.Key).ShouldBe(fresh.EditsOn.Select(g => g.Key), ignoreOrder: true, at);
        foreach (var on in fresh.EditsOn)
        {
            kept.EditsOn[on.Key].ShouldBe(on, at);
        }
        kept.Traits.Keys.ShouldBe(fresh.Traits.Keys, ignoreOrder: true, at);
        foreach (var (record, traits) in fresh.Traits)
        {
            Pairs(kept.Traits[record]).ShouldBe(Pairs(traits), at);
        }
        kept.Matched.Keys.ShouldBe(fresh.Matched.Keys, ignoreOrder: true, at);
        foreach (var (rule, records) in fresh.Matched)
        {
            kept.Matched[rule].ShouldBe(records, at);
        }
        kept.Problems.ShouldBe(fresh.Problems, at);
        kept.Written.ShouldBe(fresh.Written, at);
        var written = kept.Written.ToLookup(w => w.Edit.Edit.Target);
        kept.WrittenOn.Keys.ShouldBe(written.Select(g => g.Key), ignoreOrder: true, at);
        foreach (var on in written)
        {
            kept.WrittenOn[on.Key].ToList().ShouldBe([.. on], at);
        }
        var all = kept.All.ToLookup(e => e.Edit.Target);
        kept.AllOn.Select(g => g.Key).ShouldBe(all.Select(g => g.Key), ignoreOrder: true, at);
        foreach (var on in all)
        {
            kept.AllOn[on.Key].ShouldBe(on, at);
            kept.AllOn.Contains(on.Key).ShouldBeTrue(at);
        }
    }

    // a framework applying in game what its writer writes, here nothing of its own
    private sealed class Lines : IRuntimeLayer, IWriter
    {
        public const string Id = "lines";

        public RuntimeLayerInfo Info => new(Id, new HashSet<Type>(), new RuntimeStage(ExtenderMessage.SkseDataLoaded, "lines.dll"));

        WriterInfo IWriter.Info => new(Id, Id);

        public IReadOnlyList<UnreadLines> Problems => [];

        public IEnumerable<RuntimeEdit> Expand(IRecordContext record) => [];

        public bool CanExpress(Edit edit, IRecordContext target) => true;

        public WriteResult Write(WriteRequest request) => new([], []);
    }

    // each layer's prints as replaying from nothing gives them
    private static void SamePrints(ReplayResult kept, ReplayResult fresh, string at)
    {
        foreach (var layer in new[] { "1", "2" })
        {
            kept.LayerPrints.Of(layer).ShouldBe(fresh.LayerPrints.Of(layer), ignoreOrder: true, at);
        }
        kept.LayerPrints.Below(["1", "2"], null).ShouldBe(fresh.LayerPrints.Below(["1", "2"], null), at);
    }

    // the records whose Edits or Traits differ between two results
    private static IEnumerable<FormKey> Differing(ReplayResult before, ReplayResult after) =>
        before.EditsOn.Select(g => g.Key).Union(after.EditsOn.Select(g => g.Key))
            .Where(k => !before.EditsOn[k].SequenceEqual(after.EditsOn[k]))
            .Union(before.Traits.Keys.Union(after.Traits.Keys).Where(k => !Pairs(before.Traits.GetValueOrDefault(k)).SequenceEqual(Pairs(after.Traits.GetValueOrDefault(k)))));

    private static List<string> Pairs(IReadOnlyDictionary<string, string?>? traits) => [.. (traits ?? new Dictionary<string, string?>()).Select(t => $"{t.Key}={t.Value}")];

    // a record whose one member throws, the rest answered by the record it wraps
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "Made by DispatchProxy.Create")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1852", Justification = "DispatchProxy.Create derives from it")]
    internal class Throwing : System.Reflection.DispatchProxy
    {
        private IRecordContext _record = null!;
        private string _member = "";
        private Func<Exception?> _thrown = null!;

        // thrown: what the member throws when read, nothing while it gives null
        public static IRecordContext Wrap(IRecordContext record, string member, Func<Exception?> thrown)
        {
            var proxy = Create<IRecordContext, Throwing>();
            ((Throwing)(object)proxy)._record = record;
            ((Throwing)(object)proxy)._member = member;
            ((Throwing)(object)proxy)._thrown = thrown;
            return proxy;
        }

        protected override object? Invoke(System.Reflection.MethodInfo? targetMethod, object?[]? args) =>
            targetMethod!.Name == _member && _thrown() is { } thrown ? throw thrown : targetMethod.Invoke(_record, args);
    }
}
