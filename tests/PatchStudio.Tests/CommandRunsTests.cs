// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using PatchStudio.ViewModels;
using ReactiveUI.Reactive;
using Shouldly;

namespace PatchStudio.Tests;

public sealed class CommandRunsTests
{
    [Fact]
    public void AFailedCommandEndsItsExecuteInErrorAsWellAsReachingItsThrownExceptions()
    {
        using var command = Failing();
        List<Exception> thrown = [];
        using var watching = command.ThrownExceptions.Subscribe(thrown.Add);
        Exception? ended = null;

        using var run = command.Execute().Subscribe(_ => { }, e => ended = e);

        thrown.ShouldHaveSingleItem().Message.ShouldBe("broken");
        ended.ShouldBeSameAs(thrown[0]);
    }

    [Fact]
    public void ASubscriberWithoutAnErrorHandlerThrowsTheFailureBackIntoTheCommandWhichReportsItAgain()
    {
        using var command = Failing();
        List<Exception> thrown = [];
        using var watching = command.ThrownExceptions.Subscribe(thrown.Add);

        using var run = command.Execute().Subscribe();

        thrown.Count.ShouldBe(2);
        thrown.ShouldAllBe(e => e.Message == "broken");
    }

    [Fact]
    public void RunningACommandReportsItsFailureOnceThroughThrownExceptionsAlone()
    {
        using var command = Failing();
        List<Exception> thrown = [];
        using var watching = command.ThrownExceptions.Subscribe(thrown.Add);

        Should.NotThrow(() => command.Run());

        thrown.ShouldHaveSingleItem().Message.ShouldBe("broken");
    }

    [Fact]
    public void RunningACommandPassesItsParameter()
    {
        List<int> ran = [];
        using var command = ReactiveCommand.Create<int>(ran.Add, outputScheduler: ImmediateScheduler.Instance);

        command.Run(7);

        ran.ShouldBe([7]);
    }

    private static ReactiveCommand<Unit, Unit> Failing() =>
        ReactiveCommand.CreateFromObservable(() => Observable.Throw<Unit>(new InvalidOperationException("broken")), outputScheduler: ImmediateScheduler.Instance);
}
