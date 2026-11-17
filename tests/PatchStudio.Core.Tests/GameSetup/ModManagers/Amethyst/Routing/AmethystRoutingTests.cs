// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.GameSetup.ModManagers.Amethyst.Routing;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup.ModManagers.Amethyst.Routing;

public sealed class AmethystRoutingTests
{
    private static readonly AmethystRouting Skyrim = AmethystRouting.Load("Skyrim Special Edition", null);

    [Theory]
    [InlineData("SKSE64_1_6_1170.dll", true, "SKSE64_1_6_1170.dll")]
    [InlineData("SKSE/Plugins/skse64_1_x.dll", false, null)]
    [InlineData("Root/D3D11.dll", true, "D3D11.dll")]
    [InlineData("a/b/Aen.JSLOT", true, "Data/SKSE/Plugins/CharGen/Presets/Aen.JSLOT")]
    [InlineData(".jslot", false, null)]
    [InlineData("x/EnbSeries/y/effect.fx", true, "EnbSeries/y/effect.fx")]
    [InlineData("Saves/a.ess", true, null)]
    [InlineData("meshes/a.nif", false, null)]
    public void RoutesLikeAmethyst(string path, bool claimed, string? destination) =>
        Skyrim.Route(path).ShouldBe(new RouteResult(claimed, destination));

    [Fact]
    public void UnknownGameHasNoRules() =>
        AmethystRouting.Load("Some Game", null).Route("d3d11.dll").ShouldBe(RouteResult.Unclaimed);
}
