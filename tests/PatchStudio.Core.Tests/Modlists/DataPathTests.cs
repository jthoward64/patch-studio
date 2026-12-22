// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists;

public sealed class DataPathTests
{
    [Theory]
    [InlineData("Meshes", @"Raider\Hat.nif", "Meshes/Raider/Hat.nif")]
    [InlineData("Meshes", @"\meshes\Raider\Hat.nif", "Meshes/Raider/Hat.nif")]
    [InlineData("Meshes", @"C:\Projects\Data\MESHES\Raider\Hat.nif", "Meshes/Raider/Hat.nif")]
    [InlineData("Materials", "data/materials/Raider/Hat.bgsm", "Materials/Raider/Hat.bgsm")]
    [InlineData("Meshes", "MyMod/Data/Hat.nif", "Meshes/MyMod/Data/Hat.nif")]
    [InlineData("Meshes", "MyData/Meshes/Hat.nif", "Meshes/MyData/Meshes/Hat.nif")]
    [InlineData("Meshes", "meshes By necrocytosis/Icon.nif", "Meshes/meshes By necrocytosis/Icon.nif")]
    [InlineData("Meshes", " ", null)]
    [InlineData("Meshes", null, null)]
    public void AFileIsReadBelowItsFolderHoweverItsRecordNamesIt(string folder, string? file, string? expected) =>
        DataPath.Below(folder, file).ShouldBe(expected);
}
