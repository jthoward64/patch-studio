// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using PatchStudio.Views;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class CloseGuardTests
{
    [Fact]
    public Task AWindowWithChangesStaysOpenUntilTheyAreResolved() => Headless.Run(async () =>
    {
        var resolves = new Queue<bool>([false, true]);
        var asked = 0;
        var window = new Window();
        CloseGuard.Attach(window, () => true, () =>
        {
            asked++;
            return Task.FromResult(resolves.Dequeue());
        });

        window.Show();
        window.Close();
        await Ui.Until(() => asked == 1, "the first ask").ConfigureAwait(true);
        window.IsVisible.ShouldBeTrue();
        window.Close();
        await Ui.Until(() => !window.IsVisible, "the window to close once resolved").ConfigureAwait(true);
        asked.ShouldBe(2);
    });
}
