// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.VirtualFolder;
using Shouldly;

namespace PatchStudio.Core.Tests.VirtualFolder;

public sealed class SlowRequestsTests : IDisposable
{
    private readonly List<string> _told = [];
    private readonly Clock _clock = new();
    private readonly SlowRequests _slow;

    public SlowRequestsTests() => _slow = new SlowRequests(_told.Add, _clock);

    public void Dispose() => _slow.Dispose();

    [Fact]
    public void ARequestIsToldOfOnlyPastATenthOfASecondAndApartPastASecondWithWhatItWasFor()
    {
        Took("Read", "fast.nif", TimeSpan.FromMilliseconds(99));
        Took("Read", "noticed.nif", TimeSpan.FromMilliseconds(250));
        Took("Open", @"\Data\slow.esp", TimeSpan.FromSeconds(2.5));
        Took("GetVolumeInfo", null, TimeSpan.FromSeconds(1));

        _told.ShouldBe([
            "slow >100 ms: Read noticed.nif took 0.250 s",
            @"slow >1 s: Open \Data\slow.esp took 2.500 s",
            "slow >1 s: GetVolumeInfo - took 1.000 s",
        ]);
    }

    [Fact]
    public void ARequestStillRunningPastTenSecondsIsToldOfOnceWithHowManyRunThenAgainWhenItEnds()
    {
        var overlay = new Overlay([("Data/Meshes/a.nif", new FolderFile("a.nif"))], "copies");
        var stuck = _slow.Begin("Read", overlay.Find(overlay.Root, "Data/Meshes/a.nif"));
        var other = _slow.Begin("Open", "b.nif");

        _clock.Pass(TimeSpan.FromSeconds(9.9));
        _slow.Check();
        _told.ShouldBeEmpty();
        other.Dispose();
        _clock.Pass(TimeSpan.FromSeconds(0.2));
        _slow.Check();
        _clock.Pass(TimeSpan.FromSeconds(290));
        _slow.Check();
        stuck.Dispose();
        stuck.Dispose();

        _told.ShouldBe([
            "slow >1 s: Open b.nif took 9.900 s",
            "stuck >10 s: Read /Data/Meshes/a.nif still running after 10.1 s, 1 running",
            "slow >1 s: Read /Data/Meshes/a.nif took 300.100 s",
        ]);
    }

    private void Took(string what, string? subject, TimeSpan time)
    {
        using var timed = _slow.Begin(what, subject);
        _clock.Pass(time);
    }

    private sealed class Clock : TimeProvider
    {
        private long _now;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _now;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) => new Still();

        public void Pass(TimeSpan time) => _now += time.Ticks;
    }

    private sealed class Still : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
