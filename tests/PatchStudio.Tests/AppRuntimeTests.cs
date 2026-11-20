// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Nodes;
using Shouldly;

namespace PatchStudio.Tests;

public sealed class AppRuntimeTests
{
    [Fact]
    public void TheAppStartsWithServerGcAndOptimizesHotCodeWithoutWaitingForStartupToEnd()
    {
        var config = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "PatchStudio.runtimeconfig.json")))!["runtimeOptions"]!["configProperties"]!;

        config["System.Runtime.TieredCompilation.CallCountingDelayMs"]!.GetValue<int>().ShouldBe(0);
        config["System.GC.Server"]!.GetValue<bool>().ShouldBeTrue();
    }
}
