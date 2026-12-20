// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

public sealed class DerivedLayerTests
{
    [Theory]
    [InlineData(DerivedLayer.MergedLists)]
    [InlineData(DerivedLayer.RestoredFields)]
    public void ADerivedLayerIsSavedAndReadBackAsTheSameKind(DerivedLayer kind)
    {
        using var tree = new TempTree();
        ProjectFolder.Create(tree.Path("P"), new("P", null, [new RulesLayer("d", "Derived", EspWriter.Id) { Derived = kind }], [new LayerItem("d")]));

        ProjectFolder.Load(tree.Path("P")).Unwrap().Project.Layers.Single().Derived.ShouldBe(kind);
    }
}
