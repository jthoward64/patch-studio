// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Core.Assets.Swf;
using Shouldly;

namespace PatchStudio.Core.Tests.Assets.Swf;

public sealed class SwfBadgeTests
{
    [Fact]
    public void ABadgeTakesHalfTheIconsSizeOverItsBottomRightQuarter()
    {
        var paths = SwfBadge.Place([Square(10, 20, 40)], [Square(-5, -5, 10)]);

        paths.Count.ShouldBe(2);
        var badge = paths[1].Contours.ShouldHaveSingleItem();
        badge.Start.ShouldBe(new Vector2(30, 40));
        badge.Segments.Select(s => s.To).ShouldBe([new(50, 40), new(50, 60), new(30, 60), new(30, 40)]);
    }

    [Fact]
    public void AnEmptyBadgeLeavesTheIconAlone()
    {
        IReadOnlyList<SwfPath> icon = [Square(0, 0, 10)];

        SwfBadge.Place(icon, []).ShouldBeSameAs(icon);
    }

    private static SwfPath Square(float x, float y, float size) => new(
        [new SwfContour(new Vector2(x, y), [new(null, new(x + size, y)), new(null, new(x + size, y + size)), new(null, new(x, y + size)), new(null, new(x, y))])],
        new SolidPaint(new SwfColor(255, 255, 255, 255)));
}
