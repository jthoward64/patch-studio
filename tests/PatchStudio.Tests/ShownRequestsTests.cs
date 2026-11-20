// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels;
using Shouldly;

namespace PatchStudio.Tests;

public sealed class ShownRequestsTests
{
    [Fact]
    public async Task RequestsRacingThePanelComingAndGoingPassOnInOrderOneAtATimeAndTheLatestAlwaysArrives()
    {
        const int Requests = 20_000;
        using var requests = new ShownRequests<int>();
        List<int> passed = [];
        var inside = 0;
        var overlapped = false;
        using var subscription = requests.Requests.Subscribe(r =>
        {
            overlapped |= Interlocked.Increment(ref inside) > 1;
            passed.Add(r);
            Interlocked.Decrement(ref inside);
        });
        using var done = new CancellationTokenSource();

        var asking = Task.Run(() =>
        {
            for (var i = 1; i <= Requests; i++)
            {
                requests.Request(i);
            }
        }, TestContext.Current.CancellationToken);
        var toggling = Task.Run(() =>
        {
            for (var i = 0; !done.IsCancellationRequested; i++)
            {
                requests.IsShown = i % 2 == 0;
            }
        }, TestContext.Current.CancellationToken);
        await asking.ConfigureAwait(true);
        await done.CancelAsync().ConfigureAwait(true);
        await toggling.ConfigureAwait(true);
        requests.IsShown = true;

        overlapped.ShouldBeFalse();
        passed.ShouldNotBeEmpty();
        passed.Zip(passed.Skip(1)).ShouldAllBe(p => p.First < p.Second);
        passed[^1].ShouldBe(Requests);
    }
}
