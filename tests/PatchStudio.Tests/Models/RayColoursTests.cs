// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Media;
using PatchStudio.Core.MeshShape;
using PatchStudio.ViewModels.Models;
using Shouldly;

namespace PatchStudio.Tests.Models;

public sealed class RayColoursTests
{
    [Fact]
    public void TheLegendKeysEachKindOfRayInTheColourItIsDrawnIn()
    {
        ((ISolidColorBrush)RayColours.Covered).Color.ShouldBe(RayColours.Of(RayKind.Blocked));
        ((ISolidColorBrush)RayColours.SeeThrough).Color.ShouldBe(RayColours.Of(RayKind.SeeThrough));
        ((ISolidColorBrush)RayColours.Open).Color.ShouldBe(RayColours.Of(RayKind.Open));
        Enum.GetValues<RayKind>().Select(RayColours.Of).Distinct().Count().ShouldBe(Enum.GetValues<RayKind>().Length);
    }
}
