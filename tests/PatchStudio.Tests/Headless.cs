// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Headless;

namespace PatchStudio.Tests;

internal static class Headless
{
    /// <summary>Runs a test on the headless app's UI thread, where the app's view models expect to run.</summary>
    public static Task Run(Func<Task> test) =>
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(Headless).Assembly).Dispatch(
            async () =>
            {
                // the Func<Task<T>> overload, which awaits the test; a bare Func<Task> binds as Func<T> and is never awaited
                await test().ConfigureAwait(true);
                return true;
            },
            TestContext.Current.CancellationToken);
}
