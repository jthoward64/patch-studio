// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Logging;

internal static class UnwatchedTasks
{
    /// <summary>Lets work go on that nothing awaits, logging and showing its failure.</summary>
    /// <param name="work">The work.</param>
    /// <param name="cancel">Once cancelled, a failure is not worth saying.</param>
    public static void Watched(this Task work, CancellationToken cancel = default) =>
        _ = work.ContinueWith(
            t =>
            {
                if (!cancel.IsCancellationRequested)
                {
                    UnwatchedFailures.Handler.OnNext(t.Exception!.GetBaseException());
                }
            },
            CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
}
