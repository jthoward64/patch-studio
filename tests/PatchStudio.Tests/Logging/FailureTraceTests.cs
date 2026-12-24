// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using Avalonia.Threading;
using PatchStudio.Logging;
using PatchStudio.Resources;
using PatchStudio.ViewModels;
using ReactiveUI.Reactive;
using Shouldly;

namespace PatchStudio.Tests.Logging;

[Collection(GlobalLog.Name)]
public sealed class FailureTraceTests
{
    [Fact]
    public void AFailureShownIsLoggedWithItsTrace()
    {
        using var log = LogCapture.Start();

        var text = ProblemText.Of(Thrown(new InvalidOperationException("broken")));

        text.ShouldBe("broken");
        log.Text.ShouldMatch(@"warn Failures: Showing a failure: broken\r?\nSystem.InvalidOperationException: broken\r?\n\s+at .*" + nameof(Thrown));
    }

    [Fact]
    public Task AFailureNothingHandlesOnTheUiThreadIsLogged() => Headless.Run(async () =>
    {
        using var log = LogCapture.Start();
        using var handled = Handled();

        Dispatcher.UIThread.Post(() => throw new InvalidOperationException("dropped"));

        await Ui.Until(() => log.Text.Contains("dropped", StringComparison.Ordinal), "the failure logged").ConfigureAwait(true);
        log.Text.ShouldContain($"crit Failures: Unhandled on the UI thread{Environment.NewLine}System.InvalidOperationException: dropped");
    });

    [Fact]
    public Task ACommandFailureNothingSubscribesToIsLoggedAndShown() => Headless.Run(async () =>
    {
        using var log = LogCapture.Start();
        List<string> shown = [];
        UnwatchedFailures.Handler.Show = shown.Add;
        try
        {
            using var command = ReactiveCommand.Create(() => throw new InvalidOperationException("unwatched"));

            command.Run(Unit.Default);

            await Ui.Until(() => shown.Count > 0, "the failure shown").ConfigureAwait(true);
        }
        finally
        {
            UnwatchedFailures.Handler.Show = null;
        }
        shown.ShouldBe(["unwatched"]);
        log.Text.ShouldContain("warn Failures: Showing a failure: unwatched");
        log.Text.ShouldNotContain("crit Failures");
    });

    private static InvalidOperationException Thrown(InvalidOperationException e)
    {
        try
        {
            throw e;
        }
        catch (InvalidOperationException caught)
        {
            return caught;
        }
    }

    /// <summary>Marks failures handled once the app's own handler has logged them, so the test run goes on.</summary>
    private static Disposable Handled()
    {
        static void Handle(object? sender, DispatcherUnhandledExceptionEventArgs e) => e.Handled = true;
        Dispatcher.UIThread.UnhandledException += Handle;
        return new(() => Dispatcher.UIThread.UnhandledException -= Handle);
    }

    private sealed class Disposable(Action dispose) : IDisposable
    {
        public void Dispose() => dispose();
    }
}
