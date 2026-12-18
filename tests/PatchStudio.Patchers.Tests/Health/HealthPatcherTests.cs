// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Health;

public sealed class HealthPatcherTests
{
    [Fact]
    public void LoadsAsABuiltPatcherAndOpensForBothGamesWithNothingButChecks()
    {
        BuiltPatchers.Get("health").Manifest.Name.ShouldBe("Health Checks");

        var skyrim = BuiltPatchers.Open("health", new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE)));
        var fallout = BuiltPatchers.Open("health", new TestModlist(GameRelease.Fallout4, new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4)));

        foreach (var session in new[] { skyrim, fallout })
        {
            session.Traits.ShouldBeEmpty();
            session.Recipes.ShouldBeEmpty();
            session.HealthChecks.ShouldBeEmpty();
        }
    }
}
