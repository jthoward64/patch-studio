// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class SuggestionStatesTests
{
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
        var replay = ProjectReplay.Replay(
            [new ApplyTrait("p:light", [steel.FormKey]), new DismissSuggestion("p:byName", "p:tag", [iron.FormKey])],
            sessions,
            r => r == iron.FormKey ? iron : steel);

        var states = SuggestionStates.For(sessions, replay, [iron, steel], TestContext.Current.CancellationToken);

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
        var replay = ProjectReplay.Replay([], sessions, f => records.Single(r => r.FormKey == f));

        var states = SuggestionStates.For(sessions, replay, records, TestContext.Current.CancellationToken);

        states.Select(s => (s.Trait.QualifiedName, s.Reason, string.Join(',', s.Records))).ShouldBe(
        [
            ("p:iron", "Order000", string.Join(',', records.Where(r => r.Name == "Iron Helmet").Select(r => r.FormKey))),
            ("p:any", "Order000", string.Join(',', records.Select(r => r.FormKey))),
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
        var replay = ProjectReplay.Replay([], sessions, f => records.Single(r => r.FormKey == f));

        Should.Throw<OperationCanceledException>(() => SuggestionStates.For(sessions, replay, records, cancel.Token));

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
        var replay = ProjectReplay.Replay([], sessions, _ => record);

        Should.Throw<OperationCanceledException>(() => SuggestionStates.For(sessions, replay, [record], new CancellationToken(true)));

        asked.ShouldBeEmpty();
    }

    // suggests p:any for every record and p:iron for iron ones, giving the record's editor ID as the reason
    private sealed class ByEditorId : IRecipe
    {
        public RecipeInfo Info { get; } = new("byEditorId", "By editor ID");

        public IEnumerable<string> TraitsFor(IRecordContext record) => Suggest(record, new HashSet<string>()).Select(s => s.Trait);

        public IEnumerable<Suggestion> Suggest(IRecordContext record, IReadOnlySet<string> dismissed) =>
            new[] { record.Name == "Iron Helmet" ? "p:iron" : null, "p:any" }.OfType<string>().Select(t => new Suggestion(t, record.EditorId!));
    }
}
