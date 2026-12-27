// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Views.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class TraitsViewTeardownTests
{
    [Fact]
    public Task AViewStillHoldingAClosedProjectsTraitsTakesThemWithoutFailing() => Headless.Run(async () =>
    {
        using var panel = await TraitsWindow.Show(new FakePatcher("Straps", [new FakeTrait("Opaque", _ => [])])).ConfigureAwait(true);
        var view = (TraitsView)panel.Window.Content!;
        panel.Traits.Dispose();

        view.DataContext = null;
        Should.NotThrow(() => view.DataContext = panel.Traits);
    });
}
