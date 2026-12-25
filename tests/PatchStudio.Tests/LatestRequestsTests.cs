// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Subjects;
using Avalonia.Threading;
using PatchStudio.Core;
using PatchStudio.ViewModels;
using Shouldly;

namespace PatchStudio.Tests;

public sealed class LatestRequestsTests
{
    [Fact]
    public Task AFailedRequestAnswersWithItsErrorAndLaterRequestsStillRun() => Headless.Run(() =>
    {
        using var requests = new Subject<int>();
        var answers = new List<Answer<int, string>>();
        using var _ = requests.Latest((n, _) => n == 2 ? Task.FromException<string>(new InvalidOperationException("two")) : Task.FromResult($"r{n}")).Subscribe(answers.Add);

        for (var request = 1; request <= 3; request++)
        {
            requests.OnNext(request);
            Dispatcher.UIThread.RunJobs();
        }

        answers.Select(a => (a.Request, a.Result, a.Error)).ShouldBe([(1, "r1", null), (2, null, new Failed("two")), (3, "r3", null)]);
        return Task.CompletedTask;
    });

    [Fact]
    public Task ANewerRequestCancelsOneStillRunningAndOnlyItAnswers() => Headless.Run(() =>
    {
        using var requests = new Subject<int>();
        var answers = new List<Answer<int, string>>();
        var first = new TaskCompletionSource<string>();
        CancellationToken firstCancel = default;
        using var _ = requests.Latest((n, cancel) =>
        {
            if (n == 1)
            {
                firstCancel = cancel;
                return first.Task;
            }
            return Task.FromResult($"r{n}");
        }).Subscribe(answers.Add);

        requests.OnNext(1);
        requests.OnNext(2);
        first.SetResult("late");
        Dispatcher.UIThread.RunJobs();

        firstCancel.IsCancellationRequested.ShouldBeTrue();
        answers.Select(a => a.Request).ShouldBe([2]);
        return Task.CompletedTask;
    });
}
