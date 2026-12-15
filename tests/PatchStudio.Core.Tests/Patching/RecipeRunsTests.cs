// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class RecipeRunsTests
{
    private static readonly TestModlist Modlist = new(GameRelease.SkyrimSE);

    [Fact]
    public void ReplacingTakesOffWhatIsNotSuggestedAgainAndKeepsWhatIsThoughAFrameworkGivesItsOwnBackAfterThePlugin()
    {
        var setup = Setup.Open("Replace");
        ProjectAction[] applied = [new ApplyTrait("p:applied", [setup.Record.FormKey]), new ApplyTrait("p:again", [setup.Record.FormKey])];
        var replay = GestureReplay.Replay(applied, setup.Sessions, setup.Find, Modlist);
        var ask = RecipeGroups.Run(setup.Sessions, [.. setup.Sessions.Recipes], new Dictionary<string, GroupChoice> { ["G"] = GroupChoice.Replace }, null, followOns: true);

        var run = RecipeRuns.Run(setup.Sessions, replay, [setup.Record], Modlist, setup.Baseline, ask, TestContext.Current.CancellationToken);

        run.Removed.ShouldBe([("p:applied", setup.Record.FormKey)]);
        run.Unkeyworded.Select(u => u.Keyword)
            .ShouldBe([new KeywordForm(setup.Keywords["plugin"]), new KeywordForm(setup.Keywords["framework"]), new KeywordForm(setup.Keywords["needer"])]);
        run.Suggestions.Select(s => s.Trait.QualifiedName).ShouldBe(["p:fresh"]);

        var after = GestureReplay.Replay([.. applied, .. RecipeRuns.Actions([run])], setup.Sessions, setup.Find, Modlist);
        var keywords = TraitStates.Effective(after, [setup.Record], Modlist, setup.Baseline, TestContext.Current.CancellationToken).Single().Keywords;
        // the framework applies after the project's plugin Edits, so it gives its keyword back
        keywords.ShouldBe(
            [setup.Keywords["kept"], setup.Keywords["shared"], setup.Keywords["again"], setup.Keywords["fresh"], setup.Keywords["framework"]],
            ignoreOrder: true);
        after.Traits[setup.Record.FormKey].Keys.ShouldBe(["p:again", "p:fresh"], ignoreOrder: true);
    }

    [Fact]
    public void AddingAlongsideTakesNothingOffAndSkippingSuggestsNothingOfAGroupTheRecordHas()
    {
        var setup = Setup.Open("Alongside");
        var replay = GestureReplay.Replay([], setup.Sessions, setup.Find, Modlist);
        SuggestionAsk Ask(GroupChoice choice) =>
            RecipeGroups.Run(setup.Sessions, [.. setup.Sessions.Recipes], new Dictionary<string, GroupChoice> { ["G"] = choice }, null, followOns: true);

        var alongside = RecipeRuns.Run(setup.Sessions, replay, [setup.Record], Modlist, setup.Baseline, Ask(GroupChoice.Merge), TestContext.Current.CancellationToken);
        var skipped = RecipeRuns.Run(setup.Sessions, replay, [setup.Record], Modlist, setup.Baseline, Ask(GroupChoice.Skip), TestContext.Current.CancellationToken);

        RecipeRuns.Actions([alongside]).Select(a => a.ShouldBeOfType<ApplyTrait>()).Select(a => (a.Trait, a.Records.Single(), a.Recipe))
            .ShouldBe([("p:again", setup.Record.FormKey, "p:r"), ("p:fresh", setup.Record.FormKey, "p:r")]);
        alongside.Unkeyworded.ShouldBeEmpty();
        RecipeRuns.Actions([skipped]).ShouldBeEmpty();
    }

    [Fact]
    public void ActionsTakeEachTraitAndKeywordOnceForEveryBatchsRecords()
    {
        var (first, second) = (FakeRecords.Armor("BatchFirst", "First"), FakeRecords.Armor("BatchSecond", "Second"));
        var keyword = new KeywordForm(FakeRecords.Keyword("BatchKeyword"));
        RecipeRun Batch(IRecordContext record) => new([], [("p:t", record.FormKey)], [(keyword, record.FormKey)], [], []);

        var actions = RecipeRuns.Actions([Batch(first), Batch(second)]);

        actions.Count.ShouldBe(2);
        var removed = actions[0].ShouldBeOfType<RemoveTrait>();
        removed.Trait.ShouldBe("p:t");
        removed.Records.ShouldBe([first.FormKey, second.FormKey]);
        var rule = actions[1].ShouldBeOfType<AddRule>().Rule;
        rule.Changes.ShouldBe([new RemoveKeyword(keyword)]);
        rule.Filter.ShouldBe(FormSets.Filter([first.FormKey, second.FormKey]));
    }

    [Fact]
    public void ATraitPickedAgainAfterAnEarlierReplaceTookItsPluginKeywordOffGetsItBackByLiftingThatRule()
    {
        var picked = new Picked("Lift");
        var first = picked.Run([]);
        first.Unkeyworded.Select(u => u.Keyword).ShouldBe([new KeywordForm(picked.Keyword)]);
        List<ProjectAction> done = [.. RecipeRuns.Actions([first])];

        picked.Picks = ["p:k"];
        var second = picked.Run(done);
        done.AddRange(RecipeRuns.Actions([second]));

        second.Suggestions.ShouldBeEmpty();
        second.Restored.Select(r => r.Keyword).ShouldBe([new KeywordForm(picked.Keyword)]);
        var after = picked.Replay(done);
        picked.Keywords(after).ShouldContain(picked.Keyword);
        after.Traits.GetValueOrDefault(picked.Record.FormKey).ShouldBeNull("the plugin gives it again, so the project applies nothing");
        ProjectReplay.Rules(GestureReplay.Record(done, picked.Sessions, picked.Find, Modlist)).SelectMany(r => r.Changes).ShouldNotContain(c => c is RemoveKeyword);
    }

    [Fact]
    public void ATraitPickedAgainWhoseKeywordARuleNotNamingRecordsTookOffIsApplied()
    {
        var picked = new Picked("Applied", ["p:k"]);
        List<ProjectAction> done = [new AddRule(new Rule(new RecordTypeIs("Armor"), [new RemoveKeyword(new KeywordForm(picked.Keyword))]))];

        var run = picked.Run(done);
        done.AddRange(RecipeRuns.Actions([run]));

        run.Restored.ShouldBeEmpty();
        run.Suggestions.Select(s => s.Trait.QualifiedName).ShouldBe(["p:k"]);
        picked.Keywords(picked.Replay(done)).ShouldContain(picked.Keyword);
    }

    [Fact]
    public void AKeywordAnotherProjectTraitGivesStaysOn()
    {
        var keyword = FakeRecords.Keyword("SharedByProject");
        var record = FakeRecords.Armor("SharedByProjectArmor", "Armor");
        var sessions = PatcherSessions.Open(
            [new FakePatcher("p", [new FakeKeywordTrait("replaced", keyword, group: "G"), new FakeKeywordTrait("other", keyword, group: "H")], [new FakeRecipe("r", _ => [], new HashSet<string> { "p:replaced" })])],
            null!);
        IRecordContext? Find(FormKey f) => f == record.FormKey ? record : null;
        var replay = GestureReplay.Replay([new ApplyTrait("p:replaced", [record.FormKey]), new ApplyTrait("p:other", [record.FormKey])], sessions, Find, Modlist);
        var ask = RecipeGroups.Run(sessions, [.. sessions.Recipes], new Dictionary<string, GroupChoice> { ["G"] = GroupChoice.Replace }, null, followOns: true);

        var run = RecipeRuns.Run(sessions, replay, [record], Modlist, _ => [], ask, TestContext.Current.CancellationToken);

        run.Unkeyworded.ShouldBeEmpty();
        run.Removed.ShouldBe([("p:replaced", record.FormKey)]);
    }

    [Fact]
    public void ListsTheGroupsOfTheTraitsTheRecipesDeclare()
    {
        var setup = Setup.Open("Groups");

        RecipeGroups.Of(setup.Sessions, setup.Sessions.Recipes).ShouldBe([("G", "G")]);
    }

    // an armor whose plugin gives keyword k; a Recipe declaring p:k picks what Picks says
    private sealed class Picked
    {
        public Picked(string prefix, string[]? picks = null)
        {
            Keyword = FakeRecords.Keyword($"{prefix}K");
            Record = FakeRecords.Armor($"{prefix}Armor", "Armor", Keyword);
            Picks = picks ?? [];
            Sessions = PatcherSessions.Open(
                [new FakePatcher("p", [new FakeKeywordTrait("k", Keyword, group: "G")], [new FakeRecipe("r", _ => Picks, new HashSet<string> { "p:k" })])], null!);
        }

        public FormKey Keyword { get; }

        public Core.Records.RecordContext Record { get; }

        public string[] Picks { get; set; }

        public PatcherSessions Sessions { get; }

        public Core.Records.RecordContext? Find(FormKey form) => form == Record.FormKey ? Record : null;

        public ReplayResult Replay(IReadOnlyList<ProjectAction> done) => GestureReplay.Replay(done, Sessions, Find, Modlist, _ => [Record]);

        public RecipeRun Run(IReadOnlyList<ProjectAction> done) => RecipeRuns.Run(
            Sessions, Replay(done), [Record], Modlist, _ => [],
            RecipeGroups.Run(Sessions, [.. Sessions.Recipes], new Dictionary<string, GroupChoice> { ["G"] = GroupChoice.Replace }, null, followOns: true),
            TestContext.Current.CancellationToken);

        public IReadOnlySet<FormKey> Keywords(ReplayResult replay) => TraitStates.Effective(replay, [Record], Modlist, _ => [], TestContext.Current.CancellationToken).Single().Keywords;
    }

    // every Trait of group G but "other" (group H), which shares the keyword "needer" needs; the Recipe suggests kept, again and fresh
    private sealed record Setup(PatcherSessions Sessions, IRecordContext Record, IReadOnlyDictionary<string, FormKey> Keywords)
    {
        public static Setup Open(string prefix)
        {
            string[] names = ["plugin", "kept", "applied", "again", "framework", "fresh", "needer", "shared"];
            var keywords = names.ToDictionary(n => n, n => FakeRecords.Keyword($"{prefix}{n}"));
            var record = FakeRecords.Armor($"{prefix}Armor", "Armor", keywords["plugin"], keywords["kept"], keywords["needer"], keywords["shared"]);
            ITrait[] traits =
            [
                .. names.Where(n => n is not "needer" and not "shared").Select(n => new FakeKeywordTrait(n, keywords[n], group: "G")),
                new FakeKeywordTrait("needer", keywords["needer"], null, "G", keywords["shared"]),
                new FakeKeywordTrait("other", keywords["shared"], group: "H"),
            ];
            var recipe = new FakeRecipe(
                "r", _ => ["p:kept", "p:again", "p:fresh"],
                new HashSet<string>(names.Where(n => n != "shared").Select(n => $"p:{n}")));
            return new Setup(PatcherSessions.Open([new FakePatcher("p", traits, [recipe])], null!), record, keywords);
        }

        public IRecordContext? Find(FormKey form) => form == Record.FormKey ? Record : null;

        public IEnumerable<AppliedEdit> Baseline(IRecordContext record) =>
            [new AppliedEdit(new Edit(record.FormKey, new AddKeyword(new KeywordForm(Keywords["framework"]))), new RuntimeOrigin("Fw", new RuleSource("Fw.ini", 1), null))];
    }
}
