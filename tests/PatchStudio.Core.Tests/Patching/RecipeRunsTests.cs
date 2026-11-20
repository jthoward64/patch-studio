// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class RecipeRunsTests
{
    private static readonly TestModlist Modlist = new(GameRelease.SkyrimSE);

    [Fact]
    public void ReplacingTakesOffWhatIsNotSuggestedAgainKeepsWhatIsAndLeavesAFrameworksTraitListed()
    {
        var setup = Setup.Open("Replace");
        ProjectAction[] applied = [new ApplyTrait("p:applied", [setup.Record.FormKey]), new ApplyTrait("p:again", [setup.Record.FormKey])];
        var replay = GestureReplay.Replay(applied, setup.Sessions, setup.Find, Modlist);
        var ask = RecipeGroups.Run(setup.Sessions, [.. setup.Sessions.Recipes], new Dictionary<string, GroupChoice> { ["G"] = GroupChoice.Replace }, null, followOns: true);

        var run = RecipeRuns.Run(setup.Sessions, replay, [setup.Record], Modlist, setup.Baseline, ask, TestContext.Current.CancellationToken);

        run.Removed.ShouldBe([("p:applied", setup.Record.FormKey)]);
        run.Unkeyworded.Select(u => u.Keyword).ShouldBe([new KeywordForm(setup.Keywords["plugin"]), new KeywordForm(setup.Keywords["needer"])]);
        run.Kept.ShouldHaveSingleItem().ShouldSatisfyAllConditions(k => k.Trait.QualifiedName.ShouldBe("p:framework"), k => k.Frameworks.ShouldBe(["Fw"]));
        run.Suggestions.Select(s => s.Trait.QualifiedName).ShouldBe(["p:fresh"]);

        var after = GestureReplay.Replay([.. applied, .. RecipeRuns.Actions([run])], setup.Sessions, setup.Find, Modlist);
        var keywords = TraitStates.Effective(after, [setup.Record], Modlist, setup.Baseline, TestContext.Current.CancellationToken).Single().Keywords;
        keywords.ShouldBe(
            [setup.Keywords["kept"], setup.Keywords["shared"], setup.Keywords["framework"], setup.Keywords["again"], setup.Keywords["fresh"]],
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

        var alongside = RecipeRuns.Run(setup.Sessions, replay, [setup.Record], Modlist, setup.Baseline, Ask(GroupChoice.Add), TestContext.Current.CancellationToken);
        var skipped = RecipeRuns.Run(setup.Sessions, replay, [setup.Record], Modlist, setup.Baseline, Ask(GroupChoice.Skip), TestContext.Current.CancellationToken);

        RecipeRuns.Actions([alongside]).Select(a => a.ShouldBeOfType<ApplyTrait>()).Select(a => (a.Trait, a.Records.Single(), a.Recipe))
            .ShouldBe([("p:again", setup.Record.FormKey, "p:r"), ("p:fresh", setup.Record.FormKey, "p:r")]);
        alongside.Kept.ShouldBeEmpty();
        RecipeRuns.Actions([skipped]).ShouldBeEmpty();
    }

    [Fact]
    public void ActionsTakeEachTraitAndKeywordOnceForEveryBatchsRecords()
    {
        var (first, second) = (FakeRecords.Armor("BatchFirst", "First"), FakeRecords.Armor("BatchSecond", "Second"));
        var keyword = new KeywordForm(FakeRecords.Keyword("BatchKeyword"));
        RecipeRun Batch(IRecordContext record) => new([], [("p:t", record.FormKey)], [(keyword, record.FormKey)], []);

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
    public void ListsTheGroupsOfTheTraitsTheRecipesDeclare()
    {
        var setup = Setup.Open("Groups");

        RecipeGroups.Of(setup.Sessions, setup.Sessions.Recipes).ShouldBe([("G", "G")]);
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
