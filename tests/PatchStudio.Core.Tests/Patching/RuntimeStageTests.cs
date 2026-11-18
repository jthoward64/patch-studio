// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class RuntimeStageTests
{
    [Fact]
    public void FrameworksOrderByMessageThenByDllAsWineListsThePluginFolder()
    {
        static RuntimeStage Skse(string dll) => new(ExtenderMessage.SkseDataLoaded, dll);
        RuntimeStage[] stages =
        [
            new(ExtenderMessage.F4seGameDataReady, "A.dll"),
            Skse("SkyPatcher.dll"),
            Skse("a.dll"),
            Skse("A_.dll"),
            Skse("po3_KeywordItemDistributor.dll"),
            Skse("AK.dll"),
            Skse("A.dll"),
        ];

        // upper-cased before comparing, so '_' sorts after letters; exact case only breaks ties
        stages.Order(RuntimeStage.GameOrder).Select(s => s.Dll).ShouldBe(
            ["A.dll", "a.dll", "AK.dll", "A_.dll", "po3_KeywordItemDistributor.dll", "SkyPatcher.dll", "A.dll"]);
    }
}
