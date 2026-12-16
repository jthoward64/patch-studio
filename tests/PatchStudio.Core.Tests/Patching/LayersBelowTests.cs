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

public sealed class LayersBelowTests
{
    private static readonly FormKey Heavy = FakeRecords.Keyword("BelowHeavy");
    private static readonly FormKey Light = FakeRecords.Keyword("BelowLight");

    private readonly List<Core.Records.RecordContext> _armors =
    [
        FakeRecords.Armor("BelowIronCuirass", "Iron Cuirass"),
        FakeRecords.Armor("BelowIronBoots", "Iron Boots", Heavy),
        FakeRecords.Armor("BelowRobe", "Mage Robe"),
        FakeRecords.Armor("BelowHood", "Leather Hood", Light),
        FakeRecords.Armor("BelowSteelPlate", "Steel Plate", Heavy),
    ];

    private readonly List<Core.Records.RecordContext> _weapons =
    [
        Weapon("BelowIronSword", "Iron Sword", Heavy),
        Weapon("BelowBow", "Hunting Bow", Light),
    ];

    private readonly Core.Records.RecordContext _list = FakeRecords.Armor("BelowList", "List");

    [Theory]
    [InlineData(1u)]
    [InlineData(2u)]
    [InlineData(3u)]
    [InlineData(4u)]
    [InlineData(5u)]
    public void EveryCutOfTheLiveReplayIsWhatReplayingTheLayersBelowItAloneGives(uint seed)
    {
        var random = new Lcg(seed);
        var sessions = Sessions();
        string[] ids = ["1", "2", "3", "4"];
        var history = new ProjectHistory(new Project("P", null, [.. ids.Select(i => new RulesLayer(i, i, EspWriter.Id))], [.. ids.Select(i => new LayerItem(i))], "1"));
        var engine = new ReplayEngine(Find, null, OfType);
        var (cuts, replayed, crossed, replayedRecords, crossingRecords) = (0, 0, 0, 0, 0);
        // each cut's view of the replay before, by its layers, whose crossing records the next keeps where the change did not touch them
        Dictionary<string, LayersBelow> before = [];
        for (var n = 0; n < 150; n++)
        {
            var current = history.Current;
            switch (random.Next(12))
            {
                case 0:
                    history.Do(current with { Stack = [.. current.Stack.OrderBy(_ => random.Next(100))] });
                    break;
                case 1:
                    var flipped = ids[random.Next(ids.Length)];
                    history.Do(current with { Stack = [.. current.Stack.Cast<LayerItem>().Select(l => l.Layer == flipped ? l with { Enabled = !l.Enabled } : l)] });
                    break;
                case 2:
                    var masking = ids[random.Next(ids.Length)];
                    history.Do(current with { Layers = [.. current.Layers.Select(l => l.Id == masking ? l with { Mask = [.. Mask(random)] } : l)] });
                    break;
                default:
                    var layer = ids[random.Next(ids.Length)];
                    var edited = current;
                    foreach (var _ in Enumerable.Range(0, 1 + random.Next(3)))
                    {
                        edited = LayerEdits.Apply(edited, layer, [new AddRule(Rule(random))]);
                    }
                    history.Do(edited);
                    break;
            }
            var project = history.Current;
            var live = engine.Apply(project.Actions(TestOrder.Plain), sessions, [], masks: LayerMasks.Of(project));
            var enabled = project.Enabled(TestOrder.Plain);
            Dictionary<string, LayersBelow> now = [];
            for (var k = 0; k <= enabled.Count; k++)
            {
                var kept = LayerOperations.Keeping(project, enabled.Take(k).Select(l => l.Id));
                var fresh = new ReplayEngine(Find, null, OfType).Apply(kept.Actions(TestOrder.Plain), sessions, [], masks: LayerMasks.Of(kept));
                var calls = 0;
                var key = string.Join(',', enabled.Take(k).Select(l => l.Id));
                var below = now[key] = new LayersBelow(live, k == enabled.Count ? null : enabled.Take(k).Select(l => l.Id).ToHashSet(StringComparer.Ordinal), new HashSet<FormKey>(),
                    new HashSet<FormKey>(), (records, masks) =>
                    {
                        calls++;
                        replayedRecords += records.Count;
                        return engine.Trial(kept.Actions(TestOrder.Plain), sessions, records, masks ?? LayerMasks.Of(project));
                    }, before.GetValueOrDefault(key));
                var at = $"seed {seed} step {n} through {k}";
                var all = Records().ToList();
                var of = below.Of(all);
                foreach (var record in all)
                {
                    below.On(record).ShouldBe(fresh.AllOn[record], $"{at} {record}");
                    of.EditsOn[record].ShouldBe(fresh.EditsOn[record], $"{at} {record}");
                    below.EditsOn[record].ShouldBe(fresh.EditsOn[record], $"{at} {record}");
                    Pairs(of.Traits.GetValueOrDefault(record)).ShouldBe(Pairs(fresh.Traits.GetValueOrDefault(record)), $"{at} {record}");
                }
                below.All().ShouldBe(fresh.All, at);
                calls.ShouldBeLessThanOrEqualTo(1, at);
                (cuts, replayed) = (cuts + 1, replayed + calls);
                crossed += live.State.Crossing.Count > 0 && k < enabled.Count ? 1 : 0;
                var cut = enabled.Take(k).Select(l => l.Id).ToHashSet(StringComparer.Ordinal);
                crossingRecords += k == enabled.Count ? 0 : live.State.Crossing.Count(c => live.State.Outcomes[c].Crossings.Any(x => cut.Contains(x.Lower!) && !cut.Contains(x.Upper!)));
            }
            before = now;
        }

        // most cuts are read off the live replay alone, and those that are not are met
        replayed.ShouldBeGreaterThan(5);
        replayed.ShouldBeLessThan(cuts / 2);
        crossed.ShouldBeGreaterThan(replayed - 1);
        // and a change replays again only the crossing records it touched
        replayedRecords.ShouldBeLessThan(crossingRecords * 3 / 4);
    }

    [Fact]
    public void AFailedReplayOfTheRecordsCrossingTheCutIsTriedAgainWhenNextAsked()
    {
        var sessions = Sessions();
        var cuirass = _armors[0].FormKey;
        var project = new Project("P", null, [new RulesLayer("1", "1", EspWriter.Id), new RulesLayer("2", "2", EspWriter.Id)], [new LayerItem("1"), new LayerItem("2")], "1");
        project = LayerEdits.Apply(project, "1", [new AddRule(new Rule(new FormIs(cuirass), [new HasTrait("p:heavy")]))]);
        project = LayerEdits.Apply(project, "2", [new AddRule(new Rule(new FormIs(cuirass), [new NotTrait("p:heavy")]))]);
        var engine = new ReplayEngine(Find, null, OfType);
        var live = engine.Apply(project.Actions(TestOrder.Plain), sessions, [], masks: LayerMasks.Of(project));
        var kept = LayerOperations.Keeping(project, ["1"]);
        var failing = true;
        var below = new LayersBelow(live, new HashSet<string>(StringComparer.Ordinal) { "1" }, new HashSet<FormKey>(), new HashSet<FormKey>(), (records, masks) =>
            failing ? throw new InvalidOperationException("unreadable") : engine.Trial(kept.Actions(TestOrder.Plain), sessions, records, masks ?? LayerMasks.Of(project)));

        Should.Throw<InvalidOperationException>(() => below.Of([cuirass]));
        failing = false;

        below.Of([cuirass]).Traits[cuirass].Keys.ShouldBe(["p:heavy"]);
    }

    private IEnumerable<FormKey> Records() => _armors.Concat(_weapons).Append(_list).Select(r => r.FormKey);

    private IEnumerable<MaskEntry> Mask(Lcg random) => Enumerable.Range(0, random.Next(3)).Select(_ => random.Next(3) switch
    {
        0 => new MaskEntry(Some(random)),
        1 => new MaskEntry(Some(random), new HasTrait(random.Next(2) == 0 ? "p:heavy" : "q:a")),
        _ => new MaskEntry(Some(random), new SetName("")),
    });

    private Rule Rule(Lcg random)
    {
        IReadOnlyList<Change> changes = [.. Enumerable.Range(0, 1 + random.Next(2)).Select(_ => Change(random))];
        RuleFilter filter = random.Next(8) switch
        {
            0 or 1 => new FormIs(Some(random)),
            2 => new AnyOf([new FormIs(Some(random)), new FormIs(Some(random))]),
            3 => new RecordTypeIs("Armor"),
            4 => new AnyOf([new RecordTypeIs("Armor"), new RecordTypeIs("Weapon")]),
            5 => new HasKeyword(new KeywordForm(Heavy)),
            _ => new AllOf([new RecordTypeIs("Armor"), Condition(random)]),
        };
        return new Rule(filter, changes);
    }

    private static RuleFilter Condition(Lcg random) => random.Next(4) switch
    {
        0 => new HasKeyword(new KeywordForm(Heavy)),
        1 => new Negated(new HasKeyword(new KeywordForm(Light))),
        2 => new TextMatches(TextSource.Name, TextMatch.Contains, "Iron", TextCase.Exact),
        _ => new TextMatches(TextSource.Name, TextMatch.Contains, "[AB]", TextCase.Exact),
    };

    private static Change Change(Lcg random) => random.Next(12) switch
    {
        0 => new HasTrait("p:heavy"),
        1 => new HasTrait("p:light", "p:recipe"),
        2 => new HasTrait("p:tag"),
        3 => new HasTrait("p:list"),
        4 => new NotTrait(random.Next(2) == 0 ? "p:heavy" : "p:list"),
        5 => new HasTrait("q:a"),
        6 => new HasTrait("q:b"),
        7 => new NotTrait("q:a"),
        8 => new SetName(random.Next(2) == 0 ? "Iron Plate" : "Cloth"),
        9 => new AddKeyword(new KeywordForm(random.Next(2) == 0 ? Heavy : Light)),
        _ => new RemoveKeyword(new KeywordForm(Heavy)),
    };

    private FormKey Some(Lcg random) => random.Next(3) == 0 ? _weapons[random.Next(_weapons.Count)].FormKey : _armors[random.Next(_armors.Count)].FormKey;

    // the weight Traits share a group, the list Trait puts each record it applies to on another record, and q's two Traits expand together
    private PatcherSessions Sessions()
    {
        var a = new FakeTrait("a", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Prefix, "[A]"))]);
        var b = new FakeTrait("b", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Prefix, "[B]"))]);
        return PatcherSessions.Open(
            [
                new FakePatcher("p", [
                    new FakeTrait("heavy", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(Heavy)))], exclusiveGroup: "weight"),
                    new FakeTrait("light", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(Light)))], exclusiveGroup: "weight"),
                    new FakeTrait("tag", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Prefix, "[T]"))]),
                    new FakeTrait("list", r => [new Edit(_list.FormKey, new AddToFormList(r.FormKey)), new Edit(r.FormKey, new SetName("Listed"))]),
                ]),
                new FakePatcher("q", [a, b], expand: (r, applied) => applied.Count == 2
                    ? [new TraitEdit(applied[^1], new Edit(r.FormKey, new AddNameTag(NameTagPosition.Prefix, "[AB]")))]
                    : applied.SelectMany(t => t.Expand(r).Select(e => new TraitEdit(t, e)))),
            ],
            null!);
    }

    private static IEnumerable<(string, string?)> Pairs(IReadOnlyDictionary<string, string?>? traits) =>
        (traits ?? new Dictionary<string, string?>()).Select(t => (t.Key, t.Value)).OrderBy(p => p.Key, StringComparer.Ordinal);

    private Core.Records.RecordContext? Find(FormKey key) => key == _list.FormKey ? _list : _armors.Concat(_weapons).FirstOrDefault(a => a.FormKey == key);

    private List<Core.Records.RecordContext> OfType(string type) => type switch
    {
        "Armor" => _armors,
        "Weapon" => _weapons,
        _ => [],
    };

    private static Core.Records.RecordContext Weapon(string editorId, string name, params FormKey[] keywords) => FakeRecords.Add(mod =>
    {
        var weapon = mod.Weapons.AddNew(editorId);
        weapon.Name = name;
        weapon.Keywords = [.. keywords.Select(k => new FormLink<IKeywordGetter>(k))];
        return new Core.Records.RecordContext(weapon, "Weapon", weapon.FormKey.ModKey, _ => null);
    });
}
