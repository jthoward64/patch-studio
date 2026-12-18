// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using Shouldly;

namespace PatchStudio.Core.Tests.Health;

public sealed class HealthResultTests
{
    private static readonly ModKey Plugin = ModKey.FromFileName("A.esp");

    private static Finding Found(HealthLevel level, string code = "c") =>
        new(level, code, new PatcherText("t"), [new PluginSubject(Plugin)], new RunRecipes("merge", [new FormKey(Plugin, 0x800)]));

    [Fact]
    public void ALineIsAsBadAsItsWorstFindingAndOkWithNone()
    {
        HealthResult.Ok("fine").Level.ShouldBe(HealthLevel.Ok);
        new HealthResult("x", [Found(HealthLevel.Warning)]).Level.ShouldBe(HealthLevel.Warning);
        new HealthResult("x", [Found(HealthLevel.Warning), Found(HealthLevel.Problem), Found(HealthLevel.Warning)]).Level.ShouldBe(HealthLevel.Problem);
    }

    [Fact]
    public void FindingsFromSeparateRunsAreEqualWhenWhatTheySayIs()
    {
        Found(HealthLevel.Problem).ShouldBe(Found(HealthLevel.Problem));
        Found(HealthLevel.Problem).GetHashCode().ShouldBe(Found(HealthLevel.Problem).GetHashCode());
        Found(HealthLevel.Problem).ShouldNotBe(Found(HealthLevel.Problem, "other"));
        Found(HealthLevel.Problem).ShouldNotBe(Found(HealthLevel.Warning));
    }
}
