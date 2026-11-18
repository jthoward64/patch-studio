// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Views.Models;
using Shouldly;

namespace PatchStudio.Tests.Models;

public sealed class TextureZoomTests
{
    [Fact]
    public void ZoomStepsRiseByAFixedFactorFromTheLeastZoomToTheMostThroughEachDoublingOfNativeSize()
    {
        var steps = TextureView.ZoomSteps(1, 6400).ToList();

        steps[0].ShouldBe(1);
        steps[^1].ShouldBe(6400);
        steps.Zip(steps.Skip(1)).ShouldAllBe(p => p.Second > p.First);
        steps.Where(z => z >= 20).Zip(steps.Where(z => z >= 20).Skip(1)).ShouldAllBe(p => (double)p.Second / p.First > 1.2 && (double)p.Second / p.First < 1.3);
        steps.ShouldContain(100);
        steps.ShouldContain(200);
    }
}
