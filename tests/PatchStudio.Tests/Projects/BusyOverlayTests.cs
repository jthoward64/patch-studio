// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Concurrency;
using System.Reactive.Subjects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class BusyOverlayTests
{
    [Fact]
    public void HoldsInputForWorkAtOnceButShowsItOnlyOnceItHasGoneOnAMomentThenFollowsItUntilItEnds()
    {
        var time = new HistoricalScheduler();
        using var work = new Subject<BusyWork?>();
        using var overlay = new BusyOverlay(work, time);
        var reading = new BusyWork("Reading", null);
        var scanning = new BusyWork("Scanning", 0.25);
        var halfway = scanning with { Done = 0.5 };
        // values reach the overlay on its scheduler, once time moves
        void Tell(BusyWork? value)
        {
            work.OnNext(value);
            time.AdvanceBy(TimeSpan.FromTicks(1));
        }

        overlay.Working.ShouldBeFalse();
        Tell(reading);
        overlay.Working.ShouldBeTrue();
        time.AdvanceBy(BusyOverlay.Delay / 2);
        Tell(null);
        overlay.Working.ShouldBeFalse();
        time.AdvanceBy(BusyOverlay.Delay);
        overlay.Shown.ShouldBeNull();

        Tell(reading);
        time.AdvanceBy(BusyOverlay.Delay / 2);
        Tell(scanning);
        overlay.Shown.ShouldBeNull();
        time.AdvanceBy(BusyOverlay.Delay / 2);
        overlay.Shown.ShouldBe(scanning);
        Tell(halfway);
        overlay.Shown.ShouldBe(halfway);
        Tell(null);
        overlay.Shown.ShouldBeNull();
        overlay.Working.ShouldBeFalse();
        BusyOverlay.Delay.ShouldBe(TimeSpan.FromMilliseconds(200));
    }
}
