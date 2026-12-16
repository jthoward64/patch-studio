// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class SuggestionStatesTests
{
    private static readonly TestModlist Modlist = new(GameRelease.SkyrimSE);

    [Fact]
    public void FollowsOnFromWhatIsSuggestedUntilNothingNewComes()
    {
        var chain = Chain.Open();
        var cuirass = FakeRecords.Armor("FollowCuirass", "Heavy Cuirass");
        var replay = GestureReplay.Replay([], chain.Sessions, _ => cuirass);

        var states = SuggestionStates.For(chain.Sessions, replay, [cuirass], Modlist, TestContext.Current.CancellationToken);

        states.Select(s => (s.Trait.QualifiedName, s.Pass, s.Guess, s.Clash)).ShouldBe([("p:heavy", 0, true, null), ("p:sturdy", 1, false, null), ("p:tough", 2, false, null)]);
    }

    [Theory]
    [InlineData("sturdiness", "p:heavy")] // what follows from the unfollowed goes with it
    [InlineData("toughness", "p:heavy,p:sturdy")]
    [InlineData("class", "p:heavy,p:sturdy,p:tough")] // suggested by the record as it stands, so kept and built on
    public void AnUnfollowedGroupIsNeitherSuggestedNorAssumedFromOtherSuggestions(string group, string suggested)
    {
        var chain = Chain.Open();
        var cuirass = FakeRecords.Armor("Unfollow" + group, "Heavy Cuirass");
        var replay = GestureReplay.Replay([], chain.Sessions, _ => cuirass);
        var ask = new SuggestionAsk([.. chain.Sessions.Recipes], Unfollow: new HashSet<string> { group });

        var states = SuggestionStates.For(chain.Sessions, replay, [cuirass], Modlist, ask, TestContext.Current.CancellationToken);

        states.Select(s => s.Trait.QualifiedName).ShouldBe(suggested.Split(','));
    }

    [Fact]
    public void ADismissedSuggestionTakesWhatFollowsFromItWithIt()
    {
        var chain = Chain.Open();
        var cuirass = FakeRecords.Armor("DismissCuirass", "Heavy Cuirass");
        var replay = GestureReplay.Replay([], chain.Sessions, _ => cuirass);
        var ask = SuggestionAsk.Shown(chain.Sessions) with { Dismissed = Project.Of([new DismissSuggestion("p:byName", "p:heavy", [cuirass.FormKey])]).Dismissals };

        SuggestionStates.For(chain.Sessions, replay, [cuirass], Modlist, ask, TestContext.Current.CancellationToken).ShouldBeEmpty();
    }

    [Fact]
    public void AnAppliedTraitIsBuiltOnWithoutBeingSuggested()
    {
        var chain = Chain.Open();
        var cuirass = FakeRecords.Armor("AppliedCuirass", "Plain Cuirass");
        var replay = GestureReplay.Replay([new ApplyTrait("p:heavy", [cuirass.FormKey])], chain.Sessions, _ => cuirass);
        var effective = TraitStates.Effective(replay, [cuirass], Modlist, _ => [], TestContext.Current.CancellationToken);

        var states = SuggestionStates.For(chain.Sessions, replay, effective, Modlist, TestContext.Current.CancellationToken);

        states.Select(s => (s.Trait.QualifiedName, s.Guess)).ShouldBe([("p:sturdy", true), ("p:tough", false)]);
    }

    [Fact]
    public void TraitsSuggestedFromOneExclusiveGroupAreFlaggedAndNotBuiltOn()
    {
        var chain = Chain.Open(clash: true);
        var cuirass = FakeRecords.Armor("ClashCuirass", "Heavy Light Cuirass");
        var replay = GestureReplay.Replay([], chain.Sessions, _ => cuirass);

        var states = SuggestionStates.For(chain.Sessions, replay, [cuirass], Modlist, TestContext.Current.CancellationToken);

        states.Select(s => (s.Trait.QualifiedName, s.Clash)).ShouldBe([("p:heavy", "p:light"), ("p:light", "p:heavy")]);
    }

    [Fact]
    public void ALaterPassDoesNotContradictTheExclusiveGroupAnEarlierOneAssumed()
    {
        var cuirass = FakeRecords.Armor("LaterPassCuirass", "Heavy Cuirass");
        var heavyKeyword = FakeRecords.Keyword("LaterPassHeavy");
        var heavy = new FakeKeywordTrait("heavy", heavyKeyword, "weight");
        var light = new FakeKeywordTrait("light", FakeRecords.Keyword("LaterPassLight"), "weight");
        var byName = new FakeRecipe("byName", r => r.Name!.Contains("Heavy", StringComparison.Ordinal) ? ["p:heavy"] : []);
        // as outfit:suggest adds a vendor keyword from the weight class without asking whether another vendor keyword is there
        var byKeyword = new FakeRecipe("byKeyword", r => r.Keywords.Contains(heavyKeyword) ? ["p:light"] : []);
        var sessions = PatcherSessions.Open([new FakePatcher("p", [heavy, light], [byName, byKeyword])], null!);
        var replay = GestureReplay.Replay([], sessions, _ => cuirass);

        var states = SuggestionStates.For(sessions, replay, [cuirass], Modlist, TestContext.Current.CancellationToken);

        states.Select(s => (s.Trait.QualifiedName, s.Guess, s.Clash)).ShouldBe([("p:heavy", true, null)]);
        SuggestionStates.Accepting(states).Select(a => a.Trait).ShouldBe(["p:heavy"]);
    }

    [Theory]
    [InlineData("Short Curtain", "p:curtain,p:low")] // both follow from the curtain, in one pass
    [InlineData("Short Tabard", "p:curtain,p:low")] // the fallback guessed with the curtain, the other a pass later
    [InlineData("Long Curtain", "p:after,p:curtain,p:risk")] // nothing else of its group, so built on once nothing else follows
    [InlineData("Long Drape", "p:after,p:drape,p:risk")] // both fallbacks stand and are built on
    [InlineData("Short Drape", "p:drape,p:low")] // the other comes once the guessed drape is assumed; what followed from the fallback goes with it
    public void AFallbackGivesWayToAnotherOfItsExclusiveGroupAndIsBuiltOnOnlyWhileItStands(string name, string suggested)
    {
        var record = FakeRecords.Armor("Fallback" + name.Replace(" ", "", StringComparison.Ordinal), name);
        var (curtainKeyword, drapeKeyword, riskKeyword) = (FakeRecords.Keyword("FallbackCurtain"), FakeRecords.Keyword("FallbackDrape"), FakeRecords.Keyword("FallbackRisk"));
        ITrait[] traits =
        [
            new FakeKeywordTrait("curtain", curtainKeyword),
            new FakeKeywordTrait("drape", drapeKeyword),
            new FakeKeywordTrait("risk", riskKeyword, "risk"),
            new FakeKeywordTrait("low", FakeRecords.Keyword("FallbackLow"), "risk"),
            new FakeTrait("after", _ => []),
        ];
        var fallbacks = new HashSet<string> { "p:risk", "p:drape" };
        var byName = new FakeRecipe("byName", r => r.Name!.Contains("Tabard", StringComparison.Ordinal) ? ["p:curtain", "p:risk"]
            : r.Name!.Contains("Drape", StringComparison.Ordinal) ? ["p:drape", "p:risk"] : ["p:curtain"], fallbacks: fallbacks);
        var byLink = new FakeRecipe("byLink", r => [.. r.Keywords.Contains(curtainKeyword) ? ["p:risk"] : Array.Empty<string>(),
            .. r.Keywords.Contains(riskKeyword) ? ["p:after"] : Array.Empty<string>()], fallbacks: fallbacks);
        var measured = new FakeRecipe("measured", r => (r.Keywords.Contains(curtainKeyword) || r.Keywords.Contains(drapeKeyword)) && r.Name!.Contains("Short", StringComparison.Ordinal) ? ["p:low"] : []);
        var sessions = PatcherSessions.Open([new FakePatcher("p", traits, [byName, byLink, measured])], null!);
        var replay = GestureReplay.Replay([], sessions, _ => record);

        var states = SuggestionStates.For(sessions, replay, [record], Modlist, TestContext.Current.CancellationToken);

        states.Select(s => (s.Trait.QualifiedName, s.Clash)).Order().ShouldBe(suggested.Split(',').Select(t => (t, (string?)null)));
        SuggestionStates.Accepting(states).Select(a => a.Trait).Order().ShouldBe(suggested.Split(','));
    }

    [Fact]
    public void AcceptingTakesEachTraitOnceForAllItsRecordsAndLeavesClashes()
    {
        var chain = Chain.Open(clash: true);
        var (plain, clashing, heavy) = (FakeRecords.Armor("AcceptPlain", "Heavy Cuirass"), FakeRecords.Armor("AcceptClash", "Heavy Light Cuirass"), FakeRecords.Armor("AcceptHeavy", "Heavy Helmet"));
        var replay = GestureReplay.Replay([], chain.Sessions, f => new[] { plain, clashing, heavy }.Single(r => r.FormKey == f));
        // two batches, as the record list works through a large selection
        var states = SuggestionStates.For(chain.Sessions, replay, [plain, clashing], Modlist, TestContext.Current.CancellationToken)
            .Concat(SuggestionStates.For(chain.Sessions, replay, [heavy], Modlist, TestContext.Current.CancellationToken));

        var both = $"{plain.FormKey},{heavy.FormKey}";
        SuggestionStates.Accepting(states).Select(a => (a.Trait, string.Join(',', a.Records), a.Recipe)).ShouldBe(
            [("p:heavy", both, "p:byName"), ("p:sturdy", both, "p:byKeyword"), ("p:tough", both, "p:byKeyword")]);
    }

    [Fact]
    public void StopsFollowingOnAfterABoundedNumberOfPasses()
    {
        var record = FakeRecords.Armor("Endless", "Endless");
        var traits = Enumerable.Range(0, 20).Select(i => new FakeTrait($"t{i}", r => [new Edit(r.FormKey, new SetName($"t{i}"))])).ToList();
        // each name suggests the next Trait, so following on never ends by itself
        var next = new FakeRecipe("next", r => [r.Name == "Endless" ? "p:t0" : $"p:t{int.Parse(r.Name![1..], System.Globalization.CultureInfo.InvariantCulture) + 1}"]);
        var sessions = PatcherSessions.Open([new FakePatcher("p", [.. traits], [next])], null!);
        var replay = GestureReplay.Replay([], sessions, _ => record);

        SuggestionStates.For(sessions, replay, [record], Modlist, TestContext.Current.CancellationToken).Count.ShouldBe(SuggestionStates.Passes);
    }

    [Fact]
    public void ListsWhatIsStillSuggestedPerTrait()
    {
        var iron = FakeRecords.Armor("SuggestIron", "Iron Helmet");
        var steel = FakeRecords.Armor("SuggestSteel", "Iron Steel Helmet");
        var heavy = new FakeTrait("heavy", _ => [], "weight");
        var light = new FakeTrait("light", _ => [], "weight");
        var tag = new FakeTrait("tag", _ => []);
        var byName = new FakeRecipe("byName", r => r.Name!.Contains("Iron", StringComparison.Ordinal) ? ["p:heavy", "p:tag", "gone:trait"] : []);
        var sessions = PatcherSessions.Open([new FakePatcher("p", [heavy, light, tag], [byName])], null!);
        var replay = GestureReplay.Replay([new ApplyTrait("p:light", [steel.FormKey])], sessions, r => r == iron.FormKey ? iron : steel);
        var ask = SuggestionAsk.Shown(sessions) with { Dismissed = Project.Of([new DismissSuggestion("p:byName", "p:tag", [iron.FormKey])]).Dismissals };

        var states = SuggestionStates.For(sessions, replay, [iron, steel], Modlist, ask, TestContext.Current.CancellationToken);

        states.Select(s => (s.Trait.QualifiedName, string.Join(',', s.Records))).ShouldBe(
        [
            ("p:heavy", iron.FormKey.ToString()),
            ("p:tag", steel.FormKey.ToString()),
        ]);
        states[0].Reason.ShouldBe("byName");
    }

    [Fact]
    public void ListsRecordsInSelectionOrderWithTheFirstRecordsReason()
    {
        List<IRecordContext> records = [.. Enumerable.Range(0, 200).Select(i => FakeRecords.Armor($"Order{i:D3}", i % 3 == 0 ? "Iron Helmet" : "Hide Helmet"))];
        var sessions = PatcherSessions.Open([new FakePatcher("p", [new FakeTrait("iron", _ => []), new FakeTrait("any", _ => [])], [new ByEditorId()])], null!);
        var replay = GestureReplay.Replay([], sessions, f => records.Single(r => r.FormKey == f));

        var states = SuggestionStates.For(sessions, replay, records, Modlist, TestContext.Current.CancellationToken);

        states.Select(s => (s.Trait.QualifiedName, s.Reason, string.Join(',', s.Records))).ShouldBe(
        [
            ("p:iron", "Order000", string.Join(',', records.Where(r => r.Name == "Iron Helmet").Select(r => r.FormKey))),
            ("p:any", "Order000", string.Join(',', records.Select(r => r.FormKey))),
        ]);
    }

    [Fact]
    public void AsksOnlyTheRecipesAsked()
    {
        var chain = Chain.Open();
        var cuirass = FakeRecords.Armor("OnlyAskedCuirass", "Heavy Cuirass");
        var replay = GestureReplay.Replay([], chain.Sessions, _ => cuirass);
        var byName = chain.Sessions.FindRecipe("p:byName")!;

        SuggestionStates.For(chain.Sessions, replay, [cuirass], Modlist, new SuggestionAsk([byName]), TestContext.Current.CancellationToken)
            .Select(s => s.Trait.QualifiedName).ShouldBe(["p:heavy"]);
    }

    [Fact]
    public void ARunOnlyRecipeIsNotShownButSuggestsWhenRunEvenForAQuietPatcher()
    {
        var record = FakeRecords.Armor("RunOnly", "Iron Helmet");
        var sessions = PatcherSessions.Open([new FakePatcher("p", [new FakeTrait("tag", _ => [])], [new FakeRecipe("run", _ => ["p:tag"], runOnly: true)])], null!, new HashSet<string> { "p" });
        var replay = GestureReplay.Replay([], sessions, _ => record);

        SuggestionStates.For(sessions, replay, [record], Modlist, TestContext.Current.CancellationToken).ShouldBeEmpty();
        SuggestionStates.For(sessions, replay, [record], Modlist, new SuggestionAsk([.. sessions.Recipes], Running: true), TestContext.Current.CancellationToken)
            .Select(s => s.Trait.QualifiedName).ShouldBe(["p:tag"]);
    }

    [Fact]
    public void ASexKeepsWhatDoesNotDependOnMeshesAndDropsTheOtherSexes()
    {
        var record = FakeRecords.Armor("BySex", "Iron Helmet");
        var sessions = PatcherSessions.Open([new FakePatcher("p", [new FakeTrait("women", _ => []), new FakeTrait("men", _ => []), new FakeTrait("any", _ => [])], [new BySex()])], null!);
        var replay = GestureReplay.Replay([], sessions, _ => record);

        SuggestionStates.For(sessions, replay, [record], Modlist, new SuggestionAsk([.. sessions.Recipes], Running: true, Sex: MaleFemaleGender.Male), TestContext.Current.CancellationToken)
            .Select(s => s.Trait.QualifiedName).ShouldBe(["p:men", "p:any"]);
    }

    [Fact]
    public void ASkippedGroupIsNotSuggestedForARecordAlreadyHavingAnyOfItAsItStands()
    {
        var (plainKeyword, taggedKeyword) = (FakeRecords.Keyword("SkipFirst"), FakeRecords.Keyword("SkipTagged"));
        var tagged = FakeRecords.Armor("SkipTaggedArmor", "Iron Helmet", taggedKeyword);
        var plain = FakeRecords.Armor("SkipPlainArmor", "Iron Helmet");
        ITrait[] traits =
        [
            new FakeKeywordTrait("first", plainKeyword, group: "G"), new FakeKeywordTrait("tagged", taggedKeyword, group: "G"), new FakeTrait("second", _ => [], group: "G"),
            new FakeTrait("other", _ => []),
        ];
        // one Recipe suggests the first of the group, another the second, so skipping judged on assumed Traits would drop the second
        IRecipe[] recipes = [new FakeRecipe("one", _ => ["p:first", "p:other"]), new FakeRecipe("two", _ => ["p:second"])];
        var sessions = PatcherSessions.Open([new FakePatcher("p", traits, recipes)], null!);
        var replay = GestureReplay.Replay([], sessions, f => f == tagged.FormKey ? tagged : plain);
        var ask = new SuggestionAsk([.. sessions.Recipes], Running: true, Skip: new HashSet<string> { "G" });

        var states = SuggestionStates.For(sessions, replay, [tagged, plain], Modlist, ask, TestContext.Current.CancellationToken);

        states.Select(s => (s.Trait.QualifiedName, string.Join(',', s.Records))).ShouldBe(
        [
            ("p:other", $"{tagged.FormKey},{plain.FormKey}"),
            ("p:first", plain.FormKey.ToString()),
            ("p:second", plain.FormKey.ToString()),
        ]);
    }

    [Fact]
    public void AsksNoFurtherRecipeOnceCancelled()
    {
        List<IRecordContext> records = [.. Enumerable.Range(0, 50).Select(i => FakeRecords.Armor($"Cancel{i}", "Iron Helmet"))];
        using var cancel = new CancellationTokenSource();
        var cancelledOn = new ConcurrentBag<string>();
        var askedAfter = new ConcurrentBag<string>();
        var first = new FakeRecipe("first", r =>
        {
            if (r.EditorId == "Cancel0")
            {
                cancelledOn.Add(r.EditorId);
                cancel.Cancel();
            }
            return ["p:tag"];
        });
        var second = new FakeRecipe("second", r =>
        {
            askedAfter.Add(r.EditorId!);
            return ["p:tag"];
        });
        var sessions = PatcherSessions.Open([new FakePatcher("p", [new FakeTrait("tag", _ => [])], [first, second])], null!);
        var replay = GestureReplay.Replay([], sessions, f => records.Single(r => r.FormKey == f));

        Should.Throw<OperationCanceledException>(() => SuggestionStates.For(sessions, replay, records, Modlist, cancel.Token));

        cancelledOn.ShouldBe(["Cancel0"]);
        askedAfter.ShouldNotContain("Cancel0");
    }

    [Fact]
    public void AsksNothingWhenAlreadyCancelled()
    {
        var asked = new ConcurrentBag<string>();
        var byName = new FakeRecipe("byName", r =>
        {
            asked.Add(r.EditorId!);
            return ["p:tag"];
        });
        var record = FakeRecords.Armor("Precancelled", "Iron Helmet");
        var sessions = PatcherSessions.Open([new FakePatcher("p", [new FakeTrait("tag", _ => [])], [byName])], null!);
        var replay = GestureReplay.Replay([], sessions, _ => record);

        Should.Throw<OperationCanceledException>(() => SuggestionStates.For(sessions, replay, [record], Modlist, new CancellationToken(true)));

        asked.ShouldBeEmpty();
    }

    // p:women from the women's meshes, p:men from the men's, and p:any from neither
    private sealed class BySex : IRecipe
    {
        public RecipeInfo Info { get; } = new("bySex", "By sex");

        public IReadOnlySet<string> RecordTypes => FakeRecipe.AnyItem;

        public IReadOnlySet<string> Traits { get; } = new HashSet<string> { "p:women", "p:men", "p:any" };

        public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) =>
            [new("p:women", "", MaleFemaleGender.Female), new("p:men", "", MaleFemaleGender.Male), new("p:any", "")];
    }

    // suggests p:any for every record and p:iron for iron ones, giving the record's editor ID as the reason
    private sealed class ByEditorId : IRecipe
    {
        public RecipeInfo Info { get; } = new("byEditorId", "By editor ID");

        public IReadOnlySet<string> RecordTypes => FakeRecipe.AnyItem;

        public IReadOnlySet<string> Traits { get; } = new HashSet<string> { "p:iron", "p:any" };

        public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) =>
            new[] { record.Name == "Iron Helmet" ? "p:iron" : null, "p:any" }.OfType<string>().Select(t => new Suggestion(t, record.EditorId!));
    }

    // byName guesses heavy (and light, when clashing) from the name; heavy and light add their keyword, sturdy follows from heavy's and tough from sturdy's;
    // heavy and light are of Trait group class, sturdy of sturdiness, tough of toughness
    private sealed record Chain(PatcherSessions Sessions)
    {
        public static Chain Open(bool clash = false)
        {
            var (heavyKeyword, lightKeyword, sturdyKeyword) = (FakeRecords.Keyword("ChainHeavy"), FakeRecords.Keyword("ChainLight"), FakeRecords.Keyword("ChainSturdy"));
            var group = clash ? "weight" : null;
            ITrait[] traits =
            [
                new FakeTrait("heavy", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(heavyKeyword)))], group, group: "class"),
                new FakeTrait("light", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(lightKeyword)))], group, group: "class"),
                new FakeTrait("sturdy", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(sturdyKeyword)))], group: "sturdiness"),
                new FakeTrait("tough", _ => [], group: "toughness"),
            ];
            var byName = new FakeRecipe("byName", r => [.. r.Name!.Contains("Heavy", StringComparison.Ordinal) ? ["p:heavy"] : Array.Empty<string>(),
                .. clash && r.Name.Contains("Light", StringComparison.Ordinal) ? ["p:light"] : Array.Empty<string>()]);
            var byKeyword = new FakeRecipe("byKeyword", r => [.. r.Keywords.Contains(heavyKeyword) ? ["p:sturdy"] : Array.Empty<string>(),
                .. r.Keywords.Contains(sturdyKeyword) ? ["p:tough"] : Array.Empty<string>()]);
            return new Chain(PatcherSessions.Open([new FakePatcher("p", traits, [byName, byKeyword])], null!));
        }
    }
}
