// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Threading;
using PatchStudio.Resources;

namespace PatchStudio.Logging;

/// <summary>Takes the failures of work nothing awaits and of commands whose <c>ThrownExceptions</c> nothing subscribes to: each is logged, and shown while there is a window to show it.</summary>
internal sealed class UnwatchedFailures : IObserver<Exception>
{
    private UnwatchedFailures()
    {
    }

    /// <summary>The one ReactiveUI is given, which it keeps for the process.</summary>
    public static UnwatchedFailures Handler { get; } = new();

    /// <summary>Shows what a failure says, on the UI thread; null while no window can.</summary>
    public Action<string>? Show { get; set; }

    public void OnNext(Exception value)
    {
        // logs it too
        var text = ProblemText.Of(value);
        Dispatcher.UIThread.Post(() => Show?.Invoke(text));
    }

    public void OnError(Exception error) => OnNext(error);

    public void OnCompleted()
    {
    }
}
