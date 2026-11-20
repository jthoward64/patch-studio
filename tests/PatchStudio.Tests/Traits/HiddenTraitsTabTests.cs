// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class HiddenTraitsTabTests
{
    [Fact]
    public Task ATabOutOfViewWorksOutNothingAndOnComingBackShowsOnlyTheLatestRecords() => Headless.Run(async () =>
    {
        using var gated = await GatedTraitsTab.Open("Held", "Cuirass", "Boots", "Gauntlets", "Held").ConfigureAwait(true);
        gated.Show("Cuirass");
        await Ui.Until(() => gated.AskedAfter.Contains("Cuirass") && !gated.Tab.Traits.Working, "the first records shown").ConfigureAwait(true);

        gated.Tab.IsShown = false;
        gated.Show("Boots");
        gated.Show("Gauntlets");
        // a while for any work that slipped through to start
        for (var i = 0; i < 30; i++)
        {
            await Ui.Until(() => true, "a pass of the dispatcher").ConfigureAwait(true);
            await Task.Delay(10, TestContext.Current.CancellationToken).ConfigureAwait(true);
        }

        gated.Asked.Distinct().ShouldBe(["Cuirass"]);
        gated.Tab.Traits.Working.ShouldBeFalse();
        gated.Tab.IsShown = true;
        await Ui.Until(() => gated.AskedAfter.Contains("Gauntlets") && !gated.Tab.Traits.Working, "the latest records shown").ConfigureAwait(true);
        gated.Asked.Distinct().ShouldBe(["Cuirass", "Gauntlets"]);
    });
}
