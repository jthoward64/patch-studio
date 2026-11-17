// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Avalonia.Threading;
using Shouldly;

namespace PatchStudio.Tests;

internal static class Ui
{
    /// <summary>Runs the dispatcher, as the app's own loop would, until the condition holds.</summary>
    public static async Task Until(Func<bool> condition, string what)
    {
        var waited = Stopwatch.StartNew();
        while (!condition())
        {
            waited.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(20), $"waiting for {what}");
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10, TestContext.Current.CancellationToken).ConfigureAwait(true);
        }
    }
}
