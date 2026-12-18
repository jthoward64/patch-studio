// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Health;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Health;

public sealed class HealthPatcherTests
{
    [Fact]
    public void LoadsAsABuiltPatcherAndOpensForBothGamesWithNothingButItsChecksWhichAreOkOnAnEmptyModlistWithNoProject()
    {
        BuiltPatchers.Get("health").Manifest.Name.ShouldBe("Health Checks");

        var skyrimModlist = new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE));
        var falloutModlist = new TestModlist(GameRelease.Fallout4, new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4));
        var skyrim = (BuiltPatchers.Open("health", skyrimModlist), skyrimModlist);
        var fallout = (BuiltPatchers.Open("health", falloutModlist), falloutModlist);

        foreach (var (session, modlist) in new[] { skyrim, fallout })
        {
            session.Traits.ShouldBeEmpty();
            session.Recipes.ShouldBeEmpty();
            session.HealthChecks.Select(c => c.Info.Name).ShouldBe(["plugins", "archives", "light", "links", "dirty", "patchers", "frameworks", "output", "layers", "rules", "records"]);
            session.HealthChecks.Where(c => !c.Live).Select(c => c.Info.Name).ShouldBe(["light", "links", "dirty"]);
            session.HealthChecks.ShouldAllBe(c => c.Run(new HealthAsk(modlist, null)).Findings.Count == 0);
        }
    }
}
