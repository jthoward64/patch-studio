// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ToolGeneratorTests
{
    [Fact]
    public void EveryToolNamesItsRunsApartAndIsToldBackFromThem()
    {
        var tools = Enum.GetValues<ToolKind>();

        tools.Select(ToolGenerator.Of).Distinct().Count().ShouldBe(tools.Length);
        tools.Select(t => ToolGenerator.ToolOf(ToolGenerator.Of(t))).ShouldBe(tools.Cast<ToolKind?>());
        ToolGenerator.ToolOf("item-sorting").ShouldBeNull();
    }
}
