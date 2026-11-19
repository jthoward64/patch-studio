// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.Models;

public sealed class ModelTextTests
{
    [Fact]
    public void NamesEachModelOfARecordAndItemTypesTheGameNames()
    {
        ModelText.Label(new ModelFile(ModelPart.Addon, "f.nif", Sex: MaleFemaleGender.Female) { Addon = "IronCuirassAA" }).ShouldBe("Female, armor addon IronCuirassAA");
        ModelText.Label(new ModelFile(ModelPart.Ground, "g.nif")).ShouldBe("Ground");
        ItemTypeText.Of("OneHandSword").ShouldBe("One-handed sword");
        ItemTypeText.Of("AttachPoint").ShouldBe("AttachPoint");
    }
}
