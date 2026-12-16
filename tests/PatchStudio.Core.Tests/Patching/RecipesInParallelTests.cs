// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class RecipesInParallelTests
{
    private static readonly TestModlist Modlist = new(GameRelease.SkyrimSE);

    [Fact]
    public void RecordsOfUnevenCostAskedTogetherGiveWhatAskingOneAtATimeGives()
    {
        var (sessions, records) = Open("Uneven", _ => { });
        var replay = GestureReplay.Replay([], sessions, f => records.Single(r => r.FormKey == f));
        var ask = new SuggestionAsk([.. sessions.Recipes], Running: true);

        var together = RecipeRuns.Run(sessions, replay, records, Modlist, _ => [], ask, TestContext.Current.CancellationToken);
        var oneByOne = records.Select(r => RecipeRuns.Run(sessions, replay, [r], Modlist, _ => [], ask, TestContext.Current.CancellationToken)).ToList();

        Text(RecipeRuns.Actions([together])).ShouldBe(Text(RecipeRuns.Actions(oneByOne)));
        Text(RecipeRuns.Actions([together])).ShouldNotBeEmpty();
        Clashes(together.Suggestions).ShouldBe(Clashes(oneByOne.SelectMany(r => r.Suggestions)));
        Clashes(together.Suggestions).ShouldNotBeEmpty();
    }

    [Fact]
    public void TellsOfEveryRecordDone()
    {
        var (sessions, records) = Open("Done", _ => { });
        var replay = GestureReplay.Replay([], sessions, f => records.Single(r => r.FormKey == f));
        var done = new Counts();

        RecipeRuns.Run(sessions, replay, records, Modlist, _ => [], new SuggestionAsk([.. sessions.Recipes], Running: true), done, null, cancel: TestContext.Current.CancellationToken);

        done.Order().ShouldBe(Enumerable.Range(1, records.Count));
    }

    [Fact]
    public void CancellingStopsTheRecordsBeingWorkedOnFromGoingOnAndStartsNoOther()
    {
        using var cancel = new CancellationTokenSource();
        var asked = new ConcurrentBag<string>();
        var (sessions, records) = Open("Stop", r =>
        {
            asked.Add(r.EditorId!);
            if (r.EditorId == "Stop000")
            {
                cancel.Cancel();
            }
            Thread.Sleep(20);
        });
        var replay = GestureReplay.Replay([], sessions, f => records.Single(r => r.FormKey == f));

        Should.Throw<OperationCanceledException>(() => RecipeRuns.Run(sessions, replay, records, Modlist, _ => [], new SuggestionAsk([.. sessions.Recipes], Running: true), cancel.Token));

        // each thread finishes the Recipe it is in, at most one per record it holds
        asked.Count.ShouldBeLessThanOrEqualTo(Environment.ProcessorCount + 1);
    }

    [Fact]
    public void WorksOnNoMoreRecordsAtOnceThanThereArePhysicalCores()
    {
        var (busy, most) = (0, 0);
        var (sessions, records) = Open("Cores", _ =>
        {
            var now = Interlocked.Increment(ref busy);
            InterlockedMax(ref most, now);
            Thread.Sleep(5);
            Interlocked.Decrement(ref busy);
        });
        var replay = GestureReplay.Replay([], sessions, f => records.Single(r => r.FormKey == f));

        RecipeRuns.Run(sessions, replay, records, Modlist, _ => [], new SuggestionAsk([.. sessions.Recipes], Running: true), TestContext.Current.CancellationToken);

        most.ShouldBeInRange(1, PhysicalCores.Count);
    }

    private static void InterlockedMax(ref int most, int value)
    {
        for (var seen = Volatile.Read(ref most); value > seen && Interlocked.CompareExchange(ref most, value, seen) != seen; seen = Volatile.Read(ref most))
        {
        }
    }

    // three hundred armors and a Recipe that takes far longer on some, suggesting by their place and making a clash on every fifth
    private static (PatcherSessions Sessions, List<IRecordContext> Records) Open(string name, Action<IRecordContext> asked)
    {
        List<IRecordContext> records = [.. Enumerable.Range(0, 300).Select(i => FakeRecords.Armor($"{name}{i:D3}", $"Armor {i}"))];
        var place = records.Select((r, i) => (r.FormKey, i)).ToDictionary(p => p.FormKey, p => p.i);
        var byPlace = new FakeRecipe("byPlace", r =>
        {
            asked(r);
            var i = place[r.FormKey];
            if (i % 10 == 0)
            {
                Thread.Sleep(15);
            }
            return [.. (string[])[i % 2 == 0 ? "p:even" : "p:odd"], .. i % 3 == 0 ? ["p:third"] : Array.Empty<string>(), .. i % 5 == 0 ? ["p:x", "p:y"] : Array.Empty<string>()];
        });
        ITrait[] traits = [new FakeTrait("even", _ => []), new FakeTrait("odd", _ => []), new FakeTrait("third", _ => []), new FakeTrait("x", _ => [], "G"), new FakeTrait("y", _ => [], "G")];
        return (PatcherSessions.Open([new FakePatcher("p", traits, [byPlace])], null!), records);
    }

    private static List<string> Text(IReadOnlyList<ProjectAction> actions) =>
        [.. actions.Select(a => a is ApplyTrait t ? $"{t.Trait} {t.Recipe} {string.Join(',', t.Records)}" : a.GetType().Name)];

    private static List<string> Clashes(IEnumerable<SuggestionState> states) =>
        [.. states.Where(s => s.Clash is not null).GroupBy(s => s.Trait.QualifiedName).Select(g => $"{g.Key} {string.Join(',', g.SelectMany(s => s.Records))}")];

    // reported from many threads at once
    private sealed class Counts : IProgress<int>
    {
        private readonly ConcurrentBag<int> _counts = [];

        public void Report(int value) => _counts.Add(value);

        public IEnumerable<int> Order() => _counts.Order();
    }
}
