// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class RecipeRunTypeTests
{
    private static readonly TestModlist Modlist = new(GameRelease.SkyrimSE);

    private static readonly RecipeType Covers = new(RecipeType.MeshShape, "Mesh Shape");

    private static readonly ToggleSetting Strict = new("strict", "Strict", false);

    [Fact]
    public void RecipesOfOneTypeFromSeveralPatchersAreOneTypeAfterApplySuggestions()
    {
        var sessions = PatcherSessions.Open(
            [
                new FakePatcher("a", [], [new FakeRecipe("cover", _ => [], type: Covers), new FakeRecipe("always", _ => [])]),
                new FakePatcher("b", [], [new FakeRecipe("cover", _ => [], type: new RecipeType(RecipeType.MeshShape, "Other wording")), new FakeRecipe("own", _ => [], type: new RecipeType("b:own", "Alpha"))]),
            ],
            Modlist);

        var types = RecipeRunType.Of(sessions);

        types.Select(t => t.Id).ShouldBe([RecipeRunType.SuggestionsId, "b:own", RecipeType.MeshShape]);
        types[0].Recipes.Count.ShouldBe(4);
        types[0].Running.ShouldBeFalse();
        types[2].Declared!.DisplayName.ShouldBe("Mesh Shape");
        types[2].Recipes.Select(r => r.QualifiedName).ShouldBe(["a:cover", "b:cover"]);
        types[2].Picks.Select(p => (p.Label, p.Detail)).ShouldBe([("cover", "a"), ("cover", "b")]);
    }

    [Fact]
    public void ASettingTheHostCannotAskAndATypeTakingApplySuggestionsIdAreLeftOut()
    {
        var sessions = PatcherSessions.Open(
            [
                new FakePatcher("a", [],
                [
                    new FakeRecipe("one", _ => [], type: Covers, settings: [new ChoiceSetting("empty", "Empty", [], ""), new OddSetting(), Strict]),
                    new FakeRecipe("two", _ => [], type: new RecipeType(RecipeRunType.SuggestionsId, "Impostor")),
                ]),
            ],
            Modlist);

        var types = RecipeRunType.Of(sessions);

        types.Select(t => t.Id).ShouldBe([RecipeRunType.SuggestionsId, RecipeType.MeshShape]);
        types[1].Settings.ShouldBe([Strict]);
    }

    [Fact]
    public void ApplySuggestionsTicksEachPatcherTheUserHasNotQuietened()
    {
        var sessions = PatcherSessions.Open(
            [new FakePatcher("a", [], [new FakeRecipe("one", _ => []), new FakeRecipe("two", _ => [])]), new FakePatcher("b", [], [new FakeRecipe("three", _ => [])])],
            Modlist,
            new HashSet<string> { "b" });

        RecipeRunType.Of(sessions)[0].Picks.Select(p => (p.Label, p.Recipes.Count, p.Ticked)).ShouldBe([("a", 2, true), ("b", 1, false)]);
    }

    [Fact]
    public void ASettingSeveralRecipesOfATypeDeclareShowsOnceAsTheFirstDeclaresIt()
    {
        var sessions = PatcherSessions.Open(
            [
                new FakePatcher("a", [], [new FakeRecipe("one", _ => [], type: Covers, settings: [Strict])]),
                new FakePatcher("b", [], [new FakeRecipe("two", _ => [], type: Covers, settings: [Strict with { Label = "Later" }, new NumberSetting("depth", "Depth", 2, 0, 9)])]),
            ],
            Modlist);

        RecipeRunType.Of(sessions).Single(t => t.Id == RecipeType.MeshShape).Settings.Select(s => (s.Id, s.Label)).ShouldBe([("strict", "Strict"), ("depth", "Depth")]);
    }

    [Fact]
    public void ApplySuggestionsAsksNothingOfSettingsOrMeshes()
    {
        var sessions = PatcherSessions.Open([new FakePatcher("a", [], [new FakeRecipe("one", _ => [], type: Covers, settings: [Strict])])], Modlist);
        var suggestions = RecipeRunType.Of(sessions)[0];

        suggestions.Settings.ShouldBeEmpty();
        suggestions.Measures.ShouldBeFalse();
        suggestions.Ask(sessions, [.. sessions.Recipes], new Dictionary<string, GroupChoice>(), MaleFemaleGender.Female, new Dictionary<string, object>())
            .ShouldSatisfyAllConditions(a => a.Running.ShouldBeFalse(), a => a.Sex.ShouldBeNull());
    }

    [Fact]
    public void ATypeAppliesToTheRecordTypesItsRecipesSuggestFor()
    {
        var sessions = PatcherSessions.Open(
            [new FakePatcher("a", [], [new FakeRecipe("one", _ => [], type: Covers, recordTypes: new HashSet<string> { "Armor" })])], Modlist);
        var meshShape = RecipeRunType.Of(sessions)[1];

        meshShape.AppliesTo("Armor").ShouldBeTrue();
        meshShape.AppliesTo("Weapon").ShouldBeFalse();
    }

    [Fact]
    public void ARecipeIsNotAskedAboutRecordsOfTypesItDoesNotSuggestFor()
    {
        var asked = 0;
        var recipe = new FakeRecipe("weapons", _ => { Interlocked.Increment(ref asked); return ["a:t"]; }, recordTypes: new HashSet<string> { "Weapon" });
        var sessions = PatcherSessions.Open([new FakePatcher("a", [new FakeTrait("t", _ => [])], [recipe])], Modlist);
        var armor = FakeRecords.Armor("TypedArmor", "Typed Armor");
        var replay = GestureReplay.Replay([], sessions, _ => armor);

        SuggestionStates.For(sessions, replay, [armor], Modlist, TestContext.Current.CancellationToken).ShouldBeEmpty();
        asked.ShouldBe(0);
    }

    [Fact]
    public void EveryRecipeOfARunReadsTheValuePickedForASettingAndItsDefaultOtherwise()
    {
        var sessions = PatcherSessions.Open(
            [
                new FakePatcher(
                    "a",
                    [new FakeTrait("strict", _ => []), new FakeTrait("lax", _ => [])],
                    [
                        new FakeRecipe("one", _ => ["a:strict"], type: Covers, settings: [Strict], when: a => a.Value(Strict)),
                        new FakeRecipe("two", _ => ["a:lax"], type: Covers, settings: [Strict], when: a => !a.Value(Strict)),
                    ]),
            ],
            Modlist);
        var armor = FakeRecords.Armor("SettingArmor", "Setting Armor");
        var replay = GestureReplay.Replay([], sessions, _ => armor);
        var meshShape = RecipeRunType.Of(sessions)[1];

        Suggested([]).ShouldBe(["a:lax"]);
        Suggested(new Dictionary<string, object> { ["strict"] = true }).ShouldBe(["a:strict"]);

        List<string> Suggested(Dictionary<string, object> settings) =>
        [
            .. SuggestionStates.For(
                sessions, replay, [armor], Modlist,
                meshShape.Ask(sessions, meshShape.Recipes, new Dictionary<string, GroupChoice>(), null, settings),
                TestContext.Current.CancellationToken).Select(s => s.Trait.QualifiedName),
        ];
    }

    [Fact]
    public void ATraitTheRecordShowsButCannotBeStrippedOfIsReplacedOnlyWhenTheRunReplacesItsGroupAndOnlyOnce()
    {
        // the record shows "a:shown", as a name tag would; one Recipe picks "a:new", which renames it, and another picks "a:later" once that is
        // assumed, all of one exclusive group
        var sessions = PatcherSessions.Open(
            [
                new FakePatcher(
                    "a",
                    [
                        new FakeTrait("shown", _ => [], "tag", group: "T", present: _ => true),
                        new FakeTrait("new", r => [new Edit(r.FormKey, new SetName("New"))], "tag", group: "T"),
                        new FakeTrait("later", _ => [], "tag", group: "T"),
                    ],
                    [
                        new FakeRecipe("first", _ => ["a:new"], new HashSet<string> { "a:shown", "a:new", "a:later" }, type: Covers),
                        new FakeRecipe("second", r => r.Name == "New" ? ["a:later"] : [], type: Covers),
                    ]),
            ],
            Modlist);
        var armor = FakeRecords.Armor("ShownArmor", "Shown Armor");
        var replay = GestureReplay.Replay([], sessions, _ => armor);
        var meshShape = RecipeRunType.Of(sessions)[1];

        Suggested(GroupChoice.Merge).ShouldBeEmpty();
        Suggested(GroupChoice.Replace).ShouldBe(["a:new"]);

        List<string> Suggested(GroupChoice choice) =>
        [
            .. SuggestionStates.For(
                sessions, replay, [armor], Modlist,
                meshShape.Ask(sessions, meshShape.Recipes, new Dictionary<string, GroupChoice> { ["T"] = choice }, null, new Dictionary<string, object>()),
                TestContext.Current.CancellationToken).Select(s => s.Trait.QualifiedName),
        ];
    }

    [Fact]
    public void AValueOfAnotherKindThanTheSettingsGivesItsDefault()
    {
        var ask = new RecipeAsk(new TestModlist(Mutagen.Bethesda.GameRelease.SkyrimSE), new HashSet<string>()) { Settings = new Dictionary<string, object> { ["strict"] = "yes", ["depth"] = 4.0 } };

        ask.Value(Strict).ShouldBeFalse();
        ask.Value(new NumberSetting("depth", "Depth", 2, 0, 9)).ShouldBe(4.0);
        ask.Value(new ChoiceSetting("mode", "Mode", [new SettingChoice("a", "A"), new SettingChoice("b", "B")], "b")).ShouldBe("b");
    }

    private sealed record OddSetting() : RecipeSetting("odd", "Odd", null);
}
