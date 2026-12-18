// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Concurrency;
using System.Reactive.Subjects;
using PatchStudio.Resources;
using PatchStudio.Tools;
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
    public void TellsTimedWorkHowLongItHasLeftFromItsPaceAveragedOverTimeAndCountsThatDownBetweenReports()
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

        Report(0, 0);
        Report(2, 0.125);
        (overlay.Remaining, overlay.Time).ShouldBe((null, null));
        Report(4, 0.25);
        overlay.Remaining.ShouldBe(TimeSpan.FromSeconds(12));
        overlay.Time.ShouldBe(Formats.Format(Formats.TimeLeft, "0:12"));
        time.AdvanceTo(start + TimeSpan.FromSeconds(5) + TimeSpan.FromTicks(1));
        overlay.Remaining.ShouldBe(TimeSpan.FromSeconds(11));

        // a stalled step slows the pace by its share of the last ten seconds, where the latest three reports alone would double the time left
        Report(6, 0.25);
        var slowed = 0.0625 * Math.Exp(-0.2);
        overlay.Remaining.ShouldNotBeNull().TotalSeconds.ShouldBe(0.75 / slowed, 0.001);
        overlay.Remaining.Value.ShouldBeLessThan(TimeSpan.FromSeconds(15));
        // back on pace, it climbs back towards the steady pace
        Report(8, 0.375);
        var recovered = slowed + ((1 - Math.Exp(-0.2)) * (0.0625 - slowed));
        overlay.Remaining.ShouldNotBeNull().TotalSeconds.ShouldBe(0.625 / recovered, 0.001);

        time.AdvanceBy(TimeSpan.FromSeconds(30));
        overlay.Remaining.ShouldBe(TimeSpan.Zero);
        overlay.Time.ShouldBe(Formats.Format(Formats.TimeLeft, "0:00"));
        BusyOverlay.Tick.ShouldBe(TimeSpan.FromSeconds(1));
        BusyOverlay.Reports.ShouldBe(3);
        BusyOverlay.Smoothing.ShouldBe(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void ReadsTimedReportsMadeAtTheSameMomentAsPartOfTheNextInterval()
    {
        var time = new HistoricalScheduler();
        using var work = new Subject<BusyWork?>();
        using var overlay = new BusyOverlay(work, time);
        void Report(double done) => work.OnNext(new BusyWork("Scanning", done, Timed: true));

        Report(0);
        time.AdvanceBy(TimeSpan.FromSeconds(2));
        Report(0.125);
        Report(0.1875);
        time.AdvanceBy(TimeSpan.FromSeconds(2));
        overlay.Remaining.ShouldBeNull();
        Report(0.25);
        time.AdvanceBy(TimeSpan.FromTicks(1));

        overlay.Remaining.ShouldBe(TimeSpan.FromSeconds(12));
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
        (overlay.Remaining, overlay.Time).ShouldBe((null, null));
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

    [Fact]
    public void CountedWorkTellsHowLongItHasRunAcrossItsStagesUntilOtherWorkOrTimeLeftTakesOver()
    {
        var time = new HistoricalScheduler();
        using var work = new Subject<BusyWork?>();
        using var overlay = new BusyOverlay(work, time);
        void Tell(BusyWork? value)
        {
            work.OnNext(value);
            time.AdvanceBy(TimeSpan.FromTicks(1));
        }

        Tell(new BusyWork("Reading", null));
        time.AdvanceBy(TimeSpan.FromSeconds(5));
        overlay.Time.ShouldBeNull();
        Tell(new BusyWork("Making textures", null, Counted: true));
        overlay.Time.ShouldBe(Formats.Format(Formats.TimeElapsed, "0:00"));
        time.AdvanceBy(TimeSpan.FromSeconds(65));
        overlay.Time.ShouldBe(Formats.Format(Formats.TimeElapsed, "1:05"));
        Tell(new BusyWork("Making detail", null, Counted: true));
        time.AdvanceBy(TimeSpan.FromSeconds(10));
        overlay.Time.ShouldBe(Formats.Format(Formats.TimeElapsed, "1:15"));

        Tell(new BusyWork("Building layers", null));
        overlay.Time.ShouldBeNull();
        time.AdvanceBy(TimeSpan.FromSeconds(3));
        Tell(new BusyWork("Making terrain", null, Counted: true));
        time.AdvanceBy(TimeSpan.FromSeconds(2));
        overlay.Time.ShouldBe(Formats.Format(Formats.TimeElapsed, "0:02"));
        Tell(null);
        overlay.Time.ShouldBeNull();
        time.AdvanceBy(TimeSpan.FromSeconds(5));
        overlay.Ran.ShouldBeNull();
    }

    [Fact]
    public void TheLogOfTheWorkGoingOnIsShownOnceForAllItsReportsAndLetGoWhenItEnds()
    {
        var time = new HistoricalScheduler();
        using var work = new Subject<BusyWork?>();
        using var overlay = new BusyOverlay(work, time, new LogFold());
        var log = new ToolLog();
        void Tell(BusyWork? value)
        {
            work.OnNext(value);
            time.AdvanceBy(TimeSpan.FromTicks(1));
        }

        Tell(new BusyWork("Reading", null));
        overlay.Log.ShouldBeNull();
        Tell(new BusyWork("Running", null, Counted: true, Log: log));
        var shown = overlay.Log.ShouldNotBeNull();
        shown.Source.ShouldBeSameAs(log);
        Tell(new BusyWork("Running", 0.5, Counted: true, Log: log));
        overlay.Log.ShouldBeSameAs(shown);

        Tell(new BusyWork("Running again", null, Counted: true, Log: new ToolLog()));
        overlay.Log.ShouldNotBeSameAs(shown);
        Tell(null);
        overlay.Log.ShouldBeNull();
    }
}
