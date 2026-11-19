// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Contract.Rules;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ProjectReplayTests
{
    private static readonly FormKey Heavy = FakeRecords.Keyword("ArmorHeavy");
    private static readonly FormKey Light = FakeRecords.Keyword("ArmorLight");

    private static readonly PatcherSessions Sessions = PatcherSessions.Open(
        [
            new FakePatcher("vanilla", [
                new FakeTrait("heavy", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(Heavy)))], exclusiveGroup: "weight"),
                new FakeTrait("light", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(Light)))], exclusiveGroup: "weight"),
                new FakeTrait("tag", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Prefix, "[A]"))]),
            ], [new FakeRecipe("byName", r => r.Name!.Contains("Iron", StringComparison.Ordinal) ? ["vanilla:heavy", "absent:trait", "vanilla:tag"] : [])]),
        ],
        null!);

    private readonly Core.Records.RecordContext _cuirass = FakeRecords.Armor("Cuirass", "Iron Cuirass");
    private readonly Core.Records.RecordContext _robe = FakeRecords.Armor("Robe", "Mage Robe");

    [Fact]
    public void AppliedTraitsExpandToTheirEditsWithTheirOrigin()
    {
        var result = Replay(new ApplyTrait("vanilla:heavy", [_cuirass.FormKey, _robe.FormKey]));

        result.Edits.ShouldBe(
        [
            new AppliedEdit(new Edit(_cuirass.FormKey, new AddKeyword(new KeywordForm(Heavy))), new ProjectOrigin(Applying("vanilla:heavy", _cuirass.FormKey, _robe.FormKey), "vanilla:heavy")),
            new AppliedEdit(new Edit(_robe.FormKey, new AddKeyword(new KeywordForm(Heavy))), new ProjectOrigin(Applying("vanilla:heavy", _cuirass.FormKey, _robe.FormKey), "vanilla:heavy")),
        ]);
        result.Problems.ShouldBeEmpty();
        Replay(new DismissSuggestion("vanilla:byName", "vanilla:heavy", [_cuirass.FormKey]), new ApplyRecipe("vanilla:byName", [_cuirass.FormKey]))
            .Edits.Select(e => e.Origin).Distinct().ShouldBe([new ProjectOrigin(new Rule(new FormIs(_cuirass.FormKey), []), "vanilla:tag", "vanilla:byName")]);
    }

    [Fact]
    public void EachEditIsInItsTraitsGroupItsPatchersOrManual()
    {
        var sessions = PatcherSessions.Open(
            [
                new FakePatcher("outfit", [new FakeTrait("pretty", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(Light)))], group: "SLA")]),
                new FakePatcher("vanilla", [new FakeTrait("heavy", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(Heavy)))])]),
            ],
            null!);
        var name = new Edit(_cuirass.FormKey, new SetName("Plate"));

        var result = GestureReplay.Replay(
            [new ApplyTrait("outfit:pretty", [_cuirass.FormKey]), new ApplyTrait("vanilla:heavy", [_cuirass.FormKey]), new AddRule(name)],
            sessions,
            _ => _cuirass);

        result.Edits.Select(e => (e.Edit, sessions.GroupOf(e.Origin))).ShouldBe(
        [
            (new Edit(_cuirass.FormKey, new AddKeyword(new KeywordForm(Light))), "SLA"),
            (new Edit(_cuirass.FormKey, new AddKeyword(new KeywordForm(Heavy))), "vanilla"),
            (name, PatcherSessions.ManualGroup),
        ], ignoreOrder: true);
        sessions.GroupOf(new ProjectOrigin(Applying("gone:trait", _cuirass.FormKey), "gone:trait")).ShouldBe("gone");
    }

    [Fact]
    public void ATraitReplacesTheOthersInItsExclusiveGroup()
    {
        var result = Replay(new ApplyTrait("vanilla:heavy", [_cuirass.FormKey]), new ApplyTrait("vanilla:light", [_cuirass.FormKey]));

        result.Edits.Select(e => e.Edit).ShouldBe([new Edit(_cuirass.FormKey, new AddKeyword(new KeywordForm(Light)))]);
        result.Traits[_cuirass.FormKey].Keys.ShouldBe(["vanilla:light"]);
    }

    [Fact]
    public void RemovingATraitDropsItsEdits()
    {
        var result = Replay(new ApplyTrait("vanilla:heavy", [_cuirass.FormKey, _robe.FormKey]), new RemoveTrait("vanilla:heavy", [_robe.FormKey]));

        result.Edits.Select(e => e.Edit.Target).ShouldBe([_cuirass.FormKey]);
        result.Traits.ContainsKey(_robe.FormKey).ShouldBeFalse();
    }

    [Fact]
    public void RecipesApplyTheTraitsTheyPickAndAreRecorded()
    {
        var result = Replay(new ApplyRecipe("vanilla:byName", [_cuirass.FormKey, _robe.FormKey]));

        var recipe = new Rule(new AnyOf([new FormIs(_cuirass.FormKey), new FormIs(_robe.FormKey)]), []);
        result.Edits.Select(e => e.Origin).Distinct().ShouldBe([new ProjectOrigin(recipe, "vanilla:heavy", "vanilla:byName"), new ProjectOrigin(recipe, "vanilla:tag", "vanilla:byName")]);
        result.Edits.ShouldAllBe(e => e.Edit.Target == _cuirass.FormKey);
        result.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void ARecordKeepsItsLastFlagAndNoneClearsIt()
    {
        var result = Replay(
            new SetFlag(FlagKind.Suspect, [_cuirass.FormKey, _robe.FormKey]),
            new SetFlag(FlagKind.Done, [_cuirass.FormKey]),
            new SetFlag(FlagKind.None, [_robe.FormKey]));

        result.Flags.ShouldBe(new Dictionary<FormKey, FlagKind> { [_cuirass.FormKey] = FlagKind.Done });
        result.Edits.ShouldBeEmpty();
    }

    [Fact]
    public void ManualEditsComeAndGo()
    {
        var name = new Edit(_robe.FormKey, new SetName("Robe of Testing"));
        var other = new Edit(_cuirass.FormKey, new SetName("Other"));

        var result = Replay(new AddRule(name), new AddRule(other), new RemoveRule(other));

        result.Edits.ShouldBe([AppliedEdit.Manual(name)]);
    }

    [Fact]
    public void MissingTraitsRecipesAndRecordsAreReportedNotDropped()
    {
        var gone = new FormKey(FakeRecords.Mod.ModKey, 0xFFFF);

        var result = Replay(
            new ApplyTrait("removed:trait", [_cuirass.FormKey]),
            new ApplyRecipe("removed:recipe", [_cuirass.FormKey]),
            new ApplyTrait("vanilla:tag", [gone]),
            new ApplyRecipe("vanilla:byName", [gone]));

        result.Edits.ShouldBeEmpty();
        result.Traits[_cuirass.FormKey].Keys.ShouldBe(["removed:trait"]);
        // a Recipe applied to records is no rule of the project's to name
        result.Problems.ShouldBe(
            [new RecipeMissing("removed:recipe"), new TraitMissing("removed:trait"), new RecordGone(gone) { Rule = Applying("vanilla:tag", gone) }, new RecordGone(gone)],
            ignoreOrder: true);
    }

    [Fact]
    public void APatcherExpandsItsTraitsOnARecordTogether()
    {
        var first = new FakeTrait("first", _ => []);
        var second = new FakeTrait("second", _ => []);
        // one name from both, attributed to the first; an Edit for a Trait not applied is dropped
        var combining = new FakePatcher("combine", [first, second], expand: (r, applied) =>
        [
            new(applied[0], new Edit(r.FormKey, new SetName(string.Join(' ', applied.Select(t => t.Info.Name))))),
            new(new FakeTrait("stray", _ => []), new Edit(r.FormKey, new SetName("stray"))),
        ]);
        var sessions = PatcherSessions.Open([combining], null!);

        var result = GestureReplay.Replay([new ApplyTrait("combine:second", [_cuirass.FormKey]), new ApplyTrait("combine:first", [_cuirass.FormKey])], sessions, _ => _cuirass);

        result.Edits.ShouldBe([new AppliedEdit(new Edit(_cuirass.FormKey, new SetName("second first")), new ProjectOrigin(Applying("combine:second", _cuirass.FormKey), "combine:second"))]);
    }

    [Fact]
    public void ARuleOverARecordTypeAppliesToEachOfItsRecordsTheFilterMatches()
    {
        var plain = FakeRecords.Armor("Plain", "Cloth Shirt");
        var heavy = FakeRecords.Armor("Heavy", "Iron Cuirass", Heavy);
        var rule = new Rule(
            new AllOf([new RecordTypeIs("Armor"), new AnyOf([new HasKeyword(new KeywordForm(Heavy)), new TextMatches(TextSource.Name, TextMatch.Contains, "robe", TextCase.AsciiInsensitive)])]),
            [new AddNameTag(NameTagPosition.Suffix, "[M]")]);

        var result = GestureReplay.Replay([new AddRule(rule)], Sessions, _ => null, null, t => t == "Armor" ? [plain, heavy, _robe] : []);

        result.Edits.ShouldBe(
        [
            new AppliedEdit(new Edit(heavy.FormKey, new AddNameTag(NameTagPosition.Suffix, "[M]")), new ProjectOrigin(rule)),
            new AppliedEdit(new Edit(_robe.FormKey, new AddNameTag(NameTagPosition.Suffix, "[M]")), new ProjectOrigin(rule)),
        ]);
        result.Problems.ShouldBeEmpty();
        GestureReplay.Replay([new AddRule(rule), new RemoveRule(rule)], Sessions, _ => null, null, _ => [heavy]).Edits.ShouldBeEmpty();
    }

    [Fact]
    public void ARuleNamingNoRecordsOrTypesIsLeftOutAndSaysSo()
    {
        var rule = new Rule(new HasKeyword(new KeywordForm(Heavy)), [new SetName("X")]);

        var result = GestureReplay.Replay([new AddRule(rule)], Sessions, _ => _cuirass, null, _ => [_cuirass]);

        result.Edits.ShouldBeEmpty();
        result.Problems.ShouldBe([new RuleWithoutTargets { Rule = rule }]);
    }

    [Fact]
    public void ATakenInRuleNamingAFormNoPluginHasSaysWhichLineNamesIt()
    {
        var gone = new FormKey(FakeRecords.Mod.ModKey, 0xFFFF);
        var rule = new Rule(new AnyOf([new FormIs(_cuirass.FormKey), new FormIs(gone)]), [new SetName("X")], new Contract.RuleSource("SKSE/Plugins/SkyPatcher/npc/Armory.ini", 33));

        var result = GestureReplay.Replay([new AddRule(rule)], Sessions, f => f == _cuirass.FormKey ? _cuirass : null);

        result.Edits.ShouldBe([new AppliedEdit(new Edit(_cuirass.FormKey, new SetName("X")), new ProjectOrigin(rule))]);
        result.Problems.ShouldBe([new RecordGone(gone) { Rule = rule }]);
        result.Problems[0].Rule!.Source.ShouldBe(new Contract.RuleSource("SKSE/Plugins/SkyPatcher/npc/Armory.ini", 33));
    }

    [Fact]
    public void AFilteredRuleAppliesATraitToEveryRecordItMatchesThoughItNamesNone()
    {
        var shirt = FakeRecords.Armor("Shirt", "Cloth Shirt");
        var boots = FakeRecords.Armor("Boots", "Iron Boots");
        var iron = new Rule(
            new AllOf([new RecordTypeIs("Armor"), new TextMatches(TextSource.Name, TextMatch.Contains, "Iron", TextCase.Exact)]), [new HasTrait("vanilla:tag")]);

        var result = GestureReplay.Replay([new AddRule(iron)], Sessions, _ => null, null, _ => [shirt, _cuirass, boots]);

        result.Edits.ShouldBe(
        [
            new AppliedEdit(new Edit(_cuirass.FormKey, new AddNameTag(NameTagPosition.Prefix, "[A]")), new ProjectOrigin(iron, "vanilla:tag")),
            new AppliedEdit(new Edit(boots.FormKey, new AddNameTag(NameTagPosition.Prefix, "[A]")), new ProjectOrigin(iron, "vanilla:tag")),
        ]);
        result.Traits.Keys.ShouldBe([_cuirass.FormKey, boots.FormKey], ignoreOrder: true);
        result.Traits[boots.FormKey]["vanilla:tag"].ShouldBeNull();
    }

    [Fact]
    public void RemovingAndReplacingRulesAmongManyRepeatsTakesTheFirstOfEachInPlace()
    {
        var forms = Enumerable.Range(0, 4).Select(i => new FormKey(ModKey.FromFileName("Base.esm"), (uint)(0x800 + i))).ToList();
        // few distinct rules, so most are repeats; a Recipe's step has the same rule as a bare one but is never taken out by it
        Rule Bare(int i) => new(new FormIs(forms[i % forms.Count]), []);
        Rule Named(int i) => new(new FormIs(forms[i % forms.Count]), [new SetName($"n{i % 3}")]);
        // the same sequence every run
        var seed = 7u;
        int Next(int below)
        {
            seed = (seed * 1664525) + 1013904223;
            return (int)((seed >> 8) % (uint)below);
        }
        Rule Some() => Next(2) == 0 ? Bare(Next(4)) : Named(Next(12));
        var actions = new List<ProjectAction>();
        var model = new List<(Rule Rule, bool Recipe)>();
        for (var n = 0; n < 2000; n++)
        {
            var rule = Some();
            var first = model.FindIndex(s => !s.Recipe && s.Rule.Equals(rule));
            switch (Next(5))
            {
                case 0:
                    actions.Add(new ApplyRecipe("vanilla:byName", [((FormIs)rule.Filter).Form]));
                    model.Add((new Rule(rule.Filter, []), true));
                    break;
                case 1:
                    actions.Add(new RemoveRule(rule));
                    if (first >= 0)
                    {
                        model.RemoveAt(first);
                    }
                    break;
                case 2:
                    List<Rule> instead = [.. Enumerable.Range(0, 1 + Next(3)).Select(_ => Some())];
                    actions.Add(new ReplaceRule(rule, instead));
                    if (first >= 0)
                    {
                        model.RemoveAt(first);
                        model.InsertRange(first, instead.Select(r => (r, false)));
                    }
                    break;
                default:
                    actions.Add(new AddRule(rule));
                    model.Add((rule, false));
                    break;
            }
        }

        ProjectReplay.Rules(actions).ShouldBe([.. model.Where(s => !s.Recipe).Select(s => s.Rule)]);
        actions.OfType<ReplaceRule>().Count(r => r.New.Count > 1).ShouldBeGreaterThan(100);
    }

    [Fact]
    public void TakingATraitOffOneRecordOverridesTheRuleThatAppliedItToMany()
    {
        var every = new Rule(new RecordTypeIs("Armor"), [new HasTrait("vanilla:heavy")]);

        var result = GestureReplay.Replay(
            [new AddRule(every), new RemoveTrait("vanilla:heavy", [_robe.FormKey])], Sessions, k => k == _robe.FormKey ? _robe : null, null, _ => [_cuirass, _robe]);

        result.Edits.Select(e => e.Edit.Target).ShouldBe([_cuirass.FormKey]);
        result.Traits.Keys.ShouldBe([_cuirass.FormKey]);
    }

    [Fact]
    public void AFilterSeesTheRecordAsTheStepsBeforeItLeaveIt()
    {
        var shirt = FakeRecords.Armor("Shirt", "Cloth Shirt");
        var heavyNamed = new Rule(new AllOf([new RecordTypeIs("Armor"), new HasKeyword(new KeywordForm(Heavy))]), [new SetName("Plate")]);
        var lightNamed = new Rule(new AllOf([new RecordTypeIs("Armor"), new HasKeyword(new KeywordForm(Light))]), [new SetName("Leather")]);

        var result = GestureReplay.Replay(
            [
                new ApplyTrait("vanilla:heavy", [_cuirass.FormKey]),
                new AddRule(new Edit(_robe.FormKey, new AddKeyword(new KeywordForm(Light)))),
                new AddRule(heavyNamed),
                new AddRule(lightNamed),
            ],
            Sessions,
            k => k == _cuirass.FormKey ? _cuirass : k == _robe.FormKey ? _robe : null,
            null,
            _ => [_cuirass, _robe, shirt]);

        result.Edits.Where(e => e.Edit.Change is SetName).Select(e => e.Edit).ShouldBe(
            [new Edit(_cuirass.FormKey, new SetName("Plate")), new Edit(_robe.FormKey, new SetName("Leather"))], ignoreOrder: true);
    }

    [Fact]
    public void ATraitAndAHandEditOnTheSamePartApplyInTheOrderTheyWereMade()
    {
        var added = new Edit(_cuirass.FormKey, new AddKeyword(new KeywordForm(Heavy)));
        var removed = new Edit(_cuirass.FormKey, new RemoveKeyword(new KeywordForm(Heavy)));

        Replay(new ApplyTrait("vanilla:heavy", [_cuirass.FormKey]), new AddRule(removed)).Edits.Select(e => e.Edit).ShouldBe([added, removed]);
        Replay(new AddRule(removed), new ApplyTrait("vanilla:heavy", [_cuirass.FormKey])).Edits.Select(e => e.Edit).ShouldBe([removed, added]);
    }

    private static Rule Applying(string trait, params FormKey[] records) => new(FormSets.Filter(records), [new HasTrait(trait)]);

    private ReplayResult Replay(params ProjectAction[] actions) =>
        GestureReplay.Replay(actions, Sessions, k => k == _cuirass.FormKey ? _cuirass : k == _robe.FormKey ? _robe : null);
}
