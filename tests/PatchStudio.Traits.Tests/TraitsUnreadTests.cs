// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class TraitsUnreadTests
{
    [Fact]
    public Task RecordsThatCannotBeReadLeaveNoneShownRatherThanThoseBefore() => Headless.Run(async () =>
    {
        using var gated = await GatedTraitsTab.Open("none", "Boots", "Gloves").ConfigureAwait(true);
        TraitsTarget? shown = null;
        using var showing = gated.Tab.ShownTargets.Subscribe(t => shown = t);
        gated.Show("Boots");
        await Ui.Until(() => shown is { Rows.Count: 1 } && !gated.Tab.Traits.Working, "the boots shown").ConfigureAwait(true);

        gated.Fails = true;
        gated.Show("Boots");
        await Ui.Until(() => !gated.Tab.Traits.Working, "the boots read again").ConfigureAwait(true);
        shown!.Rows.Count.ShouldBe(1);
        gated.Show("Gloves");
        await Ui.Until(() => shown.Rows.Count == 0, "nothing shown").ConfigureAwait(true);
        (gated.Tab.Traits.Summary, gated.Tab.Document.OffersOutfit).ShouldBe((null, false));

        gated.Fails = false;
        gated.Show("Gloves");
        await Ui.Until(() => shown.Rows is [{ Record.EditorId: "Gloves" }], "the gloves shown").ConfigureAwait(true);
    });
}
