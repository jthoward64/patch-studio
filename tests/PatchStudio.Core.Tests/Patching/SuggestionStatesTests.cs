// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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
    public void StopsBeforeTheNextRecordOnceCancelled()
    {
        var first = FakeRecords.Armor("CancelFirst", "Iron Helmet");
        var second = FakeRecords.Armor("CancelSecond", "Iron Boots");
        using var cancel = new CancellationTokenSource();
        var asked = new List<string>();
        var byName = new FakeRecipe("byName", r =>
        {
            asked.Add(r.EditorId!);
            cancel.Cancel();
            return ["p:tag"];
        });
        var sessions = PatcherSessions.Open([new FakePatcher("p", [new FakeTrait("tag", _ => [])], [byName])], null!);
        var replay = ProjectReplay.Replay([], sessions, r => r == first.FormKey ? first : second);

        Should.Throw<OperationCanceledException>(() => SuggestionStates.For(sessions, replay, [first, second], cancel.Token));

        asked.ShouldBe(["CancelFirst"]);
    }
}
