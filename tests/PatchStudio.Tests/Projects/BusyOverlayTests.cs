// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Concurrency;
using System.Reactive.Subjects;
using PatchStudio.Resources;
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

    [Fact]
    public void TellsTimedWorkHowLongItHasLeftFromHowFastItsLatestThreeReportsRoseAndCountsThatDownBetweenReports()
    {
        var time = new HistoricalScheduler();
        using var work = new Subject<BusyWork?>();
        using var overlay = new BusyOverlay(work, time);
        var start = time.Now;
        void Report(double seconds, double done)
        {
            time.AdvanceTo(start + TimeSpan.FromSeconds(seconds));
            work.OnNext(new BusyWork("Scanning", done, Timed: true));
            time.AdvanceBy(TimeSpan.FromTicks(1));
        }

        Report(0, 0.25);
        Report(2, 0.375);
        (overlay.Remaining, overlay.Left).ShouldBe((null, null));
        Report(4, 0.5);
        overlay.Remaining.ShouldBe(TimeSpan.FromSeconds(8));
        overlay.Left.ShouldBe(Formats.Format(Formats.TimeLeft, "0:08"));
        // the first report no longer counts: 0.375 to 0.75 over 3 seconds, where all four would give 2.5 seconds
        Report(5, 0.75);
        overlay.Remaining.ShouldBe(TimeSpan.FromSeconds(2));
        time.AdvanceTo(start + TimeSpan.FromSeconds(6) + TimeSpan.FromTicks(1));
        overlay.Remaining.ShouldBe(TimeSpan.FromSeconds(1));
        time.AdvanceBy(TimeSpan.FromSeconds(10));
        overlay.Remaining.ShouldBe(TimeSpan.Zero);
        overlay.Left.ShouldBe(Formats.Format(Formats.TimeLeft, "0:00"));
        BusyOverlay.Tick.ShouldBe(TimeSpan.FromSeconds(1));
        BusyOverlay.Reports.ShouldBe(3);
    }

    [Fact]
    public void StartsTheCountOverWhenTheShareDoneFallsAndTellsNoTimeForWorkNotTimedOrNoLongerGoingOn()
    {
        var time = new HistoricalScheduler();
        using var work = new Subject<BusyWork?>();
        using var overlay = new BusyOverlay(work, time);
        var start = time.Now;
        void Report(double seconds, BusyWork? value)
        {
            time.AdvanceTo(start + TimeSpan.FromSeconds(seconds));
            work.OnNext(value);
            time.AdvanceBy(TimeSpan.FromTicks(1));
        }
        BusyWork Timed(double? done) => new("Updating", done, Timed: true);

        Report(0, Timed(0.25));
        Report(1, Timed(0.5));
        Report(2, Timed(0.75));
        overlay.Remaining.ShouldBe(TimeSpan.FromSeconds(1));
        // a next stage starting over from nothing
        Report(3, Timed(0.125));
        overlay.Remaining.ShouldBeNull();
        Report(4, Timed(0.25));
        overlay.Remaining.ShouldBeNull();
        Report(5, Timed(0.375));
        overlay.Remaining.ShouldBe(TimeSpan.FromSeconds(5));
        Report(6, Timed(null));
        overlay.Remaining.ShouldBeNull();
        Report(7, Timed(0.5));
        Report(8, Timed(0.625));
        Report(9, Timed(0.75));
        overlay.Remaining.ShouldNotBeNull();
        Report(10, null);
        overlay.Remaining.ShouldBeNull();
        time.AdvanceBy(TimeSpan.FromSeconds(5));
        overlay.Remaining.ShouldBeNull();

        Report(20, new BusyWork("Reading", 0.25));
        Report(21, new BusyWork("Reading", 0.5));
        Report(22, new BusyWork("Reading", 0.75));
        time.AdvanceBy(TimeSpan.FromSeconds(5));
        (overlay.Remaining, overlay.Left).ShouldBe((null, null));
    }

    [Fact]
    public void TellsNoTimeForTimedWorkThatHasStoppedRising()
    {
        var time = new HistoricalScheduler();
        using var work = new Subject<BusyWork?>();
        using var overlay = new BusyOverlay(work, time);
        foreach (var _ in Enumerable.Range(0, 3))
        {
            work.OnNext(new BusyWork("Scanning", 0.5, Timed: true));
            time.AdvanceBy(TimeSpan.FromSeconds(1));
        }

        overlay.Remaining.ShouldBeNull();
    }
}
