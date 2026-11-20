// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.Localization;

public sealed class ClockTests
{
    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(0.2, "0:01")]
    [InlineData(59.2, "1:00")]
    [InlineData(61, "1:01")]
    [InlineData(3599.5, "1:00:00")]
    [InlineData(3725, "1:02:05")]
    [InlineData(93605, "26:00:05")]
    public void ReadsASpanAsAClockToTheNextWholeSecond(double seconds, string text) => Clock.Text(TimeSpan.FromSeconds(seconds)).ShouldBe(text);
}
