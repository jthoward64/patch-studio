// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Avalonia.Threading;
using Shouldly;

namespace PatchStudio.Tests;

internal static class Ui
{
    /// <summary>Runs the dispatcher, as the app's own loop would, until the condition holds.</summary>
    /// <param name="condition">What to wait for.</param>
    /// <param name="what">What it means, for the failure.</param>
    /// <param name="state">What there was instead, for the failure.</param>
    /// <param name="limit">How long to wait before failing; 20 seconds when null.</param>
    public static async Task Until(Func<bool> condition, string what, Func<string>? state = null, TimeSpan? limit = null)
    {
        var waited = Stopwatch.StartNew();
        while (!condition())
        {
            waited.Elapsed.ShouldBeLessThan(limit ?? TimeSpan.FromSeconds(20), $"waiting for {what}{(state is null ? "" : $"; {state()}")}");
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10, TestContext.Current.CancellationToken).ConfigureAwait(true);
        }
    }
}
